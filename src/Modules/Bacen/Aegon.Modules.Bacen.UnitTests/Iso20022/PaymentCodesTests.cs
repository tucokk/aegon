using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;

namespace Aegon.Modules.Bacen.UnitTests.Iso20022;

public sealed class PaymentCodesTests
{
    [Fact]
    public void Reasons_Should_CoverEveryCodeOfTheDomainTable()
    {
        // Act
        string[] codes = Enum.GetValues<PaymentRejectionReason>().Select(PaymentCodes.Code).ToArray();

        // Assert
        codes.Length.ShouldBe(46);
        codes.Distinct().Count().ShouldBe(codes.Length);
        Enum.GetValues<PaymentRejectionReason>().ShouldAllBe(r => PaymentCodes.Reason(PaymentCodes.Code(r)) == r);
    }

    [Theory]
    [InlineData("AM04", PaymentRejectionReason.InsufficientFunds)]
    [InlineData("AC03", PaymentRejectionReason.InvalidReceiverAccount)]
    [InlineData("AG12", PaymentRejectionReason.SameParticipant)]
    [InlineData("RC10", PaymentRejectionReason.UnknownReceiverParticipant)]
    [InlineData("AB03", PaymentRejectionReason.SettlementTimeout)]
    public void Reason_Should_MapTheCodeToItsBusinessName(string code, PaymentRejectionReason reason)
    {
        PaymentCodes.Reason(code).ShouldBe(reason);
    }

    [Theory]
    [InlineData("ACSP", TransactionStatus.AcceptedByReceiver)]
    [InlineData("RJCT", TransactionStatus.Rejected)]
    [InlineData("ACCC", TransactionStatus.SettledForReceiver)]
    [InlineData("ACSC", TransactionStatus.SettledForPayer)]
    public void Status_Should_MapTheCodeToItsBusinessName(string code, TransactionStatus status)
    {
        PaymentCodes.Status(code).ShouldBe(status);
        PaymentCodes.Code(status).ShouldBe(code);
    }

    [Theory]
    [InlineData("PAGPRI", PaymentServiceLevel.Instant)]
    [InlineData("PAGFRD", PaymentServiceLevel.InstantWithFraudAnalysis)]
    [InlineData("PAGAGD", PaymentServiceLevel.Scheduled)]
    public void ServiceLevel_Should_MapTheCodeToItsBusinessName(string code, PaymentServiceLevel serviceLevel)
    {
        PaymentCodes.ServiceLevel(code).ShouldBe(serviceLevel);
        PaymentCodes.Code(serviceLevel).ShouldBe(code);
    }

    [Theory]
    [InlineData("HIGH", PaymentPriority.High)]
    [InlineData("NORM", PaymentPriority.Normal)]
    public void Priority_Should_MapTheCodeToItsBusinessName(string code, PaymentPriority priority)
    {
        PaymentCodes.Priority(code).ShouldBe(priority);
        PaymentCodes.Code(priority).ShouldBe(code);
    }
}
