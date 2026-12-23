using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;

namespace Aegon.Modules.Bacen.Infrastructure.Messaging;

internal sealed class Iso20022PaymentInstructionReader : IPaymentInstructionReader
{
    public ReceivedPaymentOrders? ReadPaymentOrders(InboundMessage message)
    {
        if (message.Definition != MessageDefinitions.Pacs008)
        {
            return null;
        }

        CreditTransferMessage transfer = CreditTransfer.Read(message.Content);

        bool invalidCount = transfer.Transactions.Count != transfer.DeclaredTransactions ||
                            transfer.Transactions.Count > Payment.MaxTransactionsPerOrder;

        List<ReceivedPaymentOrder> orders =
        [
            .. transfer.Transactions
                .Select(transaction => invalidCount
                    ? new ReceivedPaymentOrder(transaction.EndToEndId, null,
                        PaymentRejectionReason.InvalidNumberOfTransactions)
                    : ToOrder(transfer, transaction))
        ];

        return new ReceivedPaymentOrders(new InstructionSource(transfer.SenderIspb, transfer.MessageId), orders);
    }

    public ReceivedReceiverResponses? ReadReceiverResponses(InboundMessage message)
    {
        if (message.Definition != MessageDefinitions.Pacs002)
        {
            return null;
        }

        PaymentStatusReportMessage report = PaymentStatusReport.Read(message.Content);

        List<ReceiverResponse> responses = report.Entries
            .Select(entry => new ReceiverResponse(entry.EndToEndId, entry.Status, entry.Reason, entry.AdditionalInformation))
            .ToList();

        return new ReceivedReceiverResponses(new InstructionSource(report.SenderIspb, report.MessageId), responses);
    }

    private static ReceivedPaymentOrder ToOrder(CreditTransferMessage transfer, CreditTransferTransaction transaction)
    {
        Result<EndToEndIdentifier> endToEndIdentifier = EndToEndIdentifier.Create(transaction.EndToEndId);
        if (endToEndIdentifier.IsFailure)
        {
            return new ReceivedPaymentOrder(
                transaction.EndToEndId, 
                null, 
                PaymentRejectionReason.InvalidEndToEndIdentifier);
        }

        var order = new PaymentOrder(
            endToEndIdentifier.Value,
            transfer.SenderIspb,
            transaction.PayerIspb,
            transaction.ReceiverIspb,
            transaction.Amount,
            transaction.Priority,
            transaction.ServiceLevel,
            transaction.OriginalInstruction,
            transaction.AcceptedAtUtc);

        return new ReceivedPaymentOrder(transaction.EndToEndId, order, null);
    }
}
