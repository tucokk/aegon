using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;

namespace Aegon.Modules.Bacen.UnitTests.Domain;

public sealed class PaymentTests
{
    private static readonly Ispb Payer = Ispb.Create("99999010").Value;
    private static readonly Ispb Receiver = Ispb.Create("99999020").Value;

    private static readonly DateTime UtcNow = new(2026, 12, 21, 14, 30, 5, DateTimeKind.Utc);
    private static readonly DateTime AcceptedAtUtc = UtcNow.AddSeconds(-2);

    private static readonly OriginalInstruction Instruction = OriginalInstruction.From("<CdtTrfTxInf/>");

    private static readonly EndToEndIdentifier Identifier =
        EndToEndIdentifier.Create("E999990102026122114309abcDEF1234").Value;

    [Fact]
    public void Initiate_Should_BlockTheAmountAndWaitForTheReceiver()
    {
        // Arrange
        PiAccount payer = Account(Payer, 1000m);

        // Act
        var payment = Payment.Initiate(Order(), payer, Account(Receiver, 0m), UtcNow);

        // Assert
        payment.Status.ShouldBe(PaymentStatus.AwaitingReceiver);
        payment.RejectionReason.ShouldBeNull();
        payment.EndToEndIdentifier.ShouldBe(Identifier);
        payment.Amount.ShouldBe(100m);
        payment.ReceivedAtUtc.ShouldBe(UtcNow);
        payer.BlockedAmount.ShouldBe(100m);
    }

    [Fact]
    public void Initiate_Should_Reject_WhenThePayerHasNoPiAccount()
    {
        // Act
        var payment = Payment.Initiate(Order(), null, Account(Receiver, 0m), UtcNow);

        // Assert
        ShouldBeRejected(payment, PaymentRejectionReason.UnknownPayerParticipant);
    }

    [Fact]
    public void Initiate_Should_Reject_WhenTheReceiverHasNoPiAccount()
    {
        // Act
        var payment = Payment.Initiate(Order(), Account(Payer, 1000m), null, UtcNow);

        // Assert
        ShouldBeRejected(payment, PaymentRejectionReason.UnknownReceiverParticipant);
    }

    [Fact]
    public void Initiate_Should_Reject_WhenAParticipantIsNotActive()
    {
        // Act
        var payment = Payment.Initiate(
            Order(),
            Account(Payer, 1000m),
            PiAccount.Open(Receiver, 0m, active: false, UtcNow),
            UtcNow);

        // Assert
        ShouldBeRejected(payment, PaymentRejectionReason.ParticipantNotActive);
    }

    [Fact]
    public void Initiate_Should_Reject_WhenThePayerAgentIsNotTheSender()
    {
        // Act
        var payment = Payment.Initiate(Order() with { SenderIspb = Ispb.Create("99999030").Value }, Account(Payer, 1000m), Account(Receiver, 0m), UtcNow);

        // Assert
        ShouldBeRejected(payment, PaymentRejectionReason.IncorrectSettlementAgent);
    }

    [Fact]
    public void Initiate_Should_Reject_WhenPayerAndReceiverAreTheSameParticipant()
    {
        // Arrange
        PiAccount account = Account(Payer, 1000m);

        // Act
        var payment = Payment.Initiate(Order() with { ReceiverIspb = Payer }, account, account, UtcNow);

        // Assert
        ShouldBeRejected(payment, PaymentRejectionReason.SameParticipant);
        account.BlockedAmount.ShouldBe(0m);
    }

    [Fact]
    public void Initiate_Should_Reject_WhenTheAmountIsZero()
    {
        // Act
        var payment = Payment.Initiate(Order() with { Amount = 0m }, Account(Payer, 1000m), Account(Receiver, 0m), UtcNow);

        // Assert
        ShouldBeRejected(payment, PaymentRejectionReason.ZeroAmount);
    }

    [Theory]
    [InlineData(-13)]
    [InlineData(13)]
    public void Initiate_Should_Reject_WhenTheIdentifierIsMoreThan12HoursAway(int hours)
    {
        // Act
        var payment = Payment.Initiate(Order(), Account(Payer, 1000m), Account(Receiver, 0m), UtcNow.AddHours(hours));

        // Assert
        ShouldBeRejected(payment, PaymentRejectionReason.InvalidEndToEndIdentifier);
    }

    [Fact]
    public void Initiate_Should_Reject_WhenThePaymentIsScheduled()
    {
        // Act
        var payment = Payment.Initiate(
            Order() with { ServiceLevel = PaymentServiceLevel.Scheduled },
            Account(Payer, 1000m),
            Account(Receiver, 0m),
            UtcNow);

        // Assert
        ShouldBeRejected(payment, PaymentRejectionReason.ContentIncompatibleWithRules);
    }

    [Fact]
    public void Initiate_Should_Reject_WhenTheAvailableBalanceIsInsufficient()
    {
        // Arrange
        PiAccount payer = Account(Payer, 99.99m);

        // Act
        var payment = Payment.Initiate(Order(), payer, Account(Receiver, 0m), UtcNow);

        // Assert
        ShouldBeRejected(payment, PaymentRejectionReason.InsufficientFunds);
        payer.BlockedAmount.ShouldBe(0m);
    }

    [Fact]
    public void Settle_Should_MoveTheBlockedAmountToTheReceiver()
    {
        // Arrange
        PiAccount payer = Account(Payer, 1000m);
        PiAccount receiver = Account(Receiver, 0m);
        var payment = Payment.Initiate(Order(), payer, receiver, UtcNow);

        // Act
        var result = payment.Settle(payer, receiver, UtcNow.AddSeconds(1));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        payment.Status.ShouldBe(PaymentStatus.Settled);
        payment.SettledAtUtc.ShouldBe(UtcNow.AddSeconds(1));
        payer.Balance.ShouldBe(900m);
        payer.BlockedAmount.ShouldBe(0m);
        receiver.Balance.ShouldBe(100m);
    }

    [Fact]
    public void Settle_Should_Fail_WhenThePaymentIsNotWaitingForTheReceiver()
    {
        // Arrange
        PiAccount payer = Account(Payer, 1000m);
        PiAccount receiver = Account(Receiver, 0m);
        var payment = Payment.Initiate(Order(), payer, receiver, UtcNow);
        payment.Settle(payer, receiver, UtcNow);

        // Act
        var result = payment.Settle(payer, receiver, UtcNow);

        // Assert
        result.Error.ShouldBe(PaymentErrors.NotAwaitingReceiver);
        payer.Balance.ShouldBe(900m);
        receiver.Balance.ShouldBe(100m);
    }

    [Fact]
    public void RejectByReceiver_Should_ReleaseTheBlockedAmount()
    {
        // Arrange
        PiAccount payer = Account(Payer, 1000m);
        var payment = Payment.Initiate(Order(), payer, Account(Receiver, 0m), UtcNow);

        // Act
        var result = payment.RejectByReceiver(payer, PaymentRejectionReason.InvalidReceiverAccount, "Conta encerrada", UtcNow.AddSeconds(1));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        payment.Status.ShouldBe(PaymentStatus.RejectedByReceiver);
        payment.RejectionReason.ShouldBe(PaymentRejectionReason.InvalidReceiverAccount);
        payment.RejectionDetails.ShouldBe("Conta encerrada");
        payment.RejectedAtUtc.ShouldBe(UtcNow.AddSeconds(1));
        payer.Balance.ShouldBe(1000m);
        payer.BlockedAmount.ShouldBe(0m);
    }

    [Fact]
    public void RejectByReceiver_Should_Fail_WhenThePaymentWasRejectedBySpi()
    {
        // Arrange
        PiAccount payer = Account(Payer, 0m);
        var payment = Payment.Initiate(Order(), payer, Account(Receiver, 0m), UtcNow);

        // Act
        var result = payment.RejectByReceiver(payer, null, null, UtcNow);

        // Assert
        result.Error.ShouldBe(PaymentErrors.NotAwaitingReceiver);
        payment.RejectionReason.ShouldBe(PaymentRejectionReason.InsufficientFunds);
    }

    [Fact]
    public void Repeat_Should_WaitForTheReceiver_WhenTheSameOrderIsStillInProgress()
    {
        // Arrange
        var payment = Payment.Initiate(Order(), Account(Payer, 1000m), Account(Receiver, 0m), UtcNow);

        // Act & Assert
        payment.Repeat(Instruction, UtcNow.AddMinutes(1)).ShouldBe(RepeatedOrderOutcome.StillInProgress);
    }

    [Fact]
    public void Repeat_Should_RepeatTheResponse_WhenTheSameOrderWasAnswered()
    {
        // Arrange
        var payment = Payment.Initiate(Order(), Account(Payer, 0m), Account(Receiver, 0m), UtcNow);

        // Act & Assert
        payment.Repeat(Instruction, UtcNow.AddHours(23)).ShouldBe(RepeatedOrderOutcome.RepeatResponse);
    }

    [Fact]
    public void Repeat_Should_ReportConflict_WhenTheContentIsDifferent()
    {
        // Arrange
        var payment = Payment.Initiate(Order(), Account(Payer, 1000m), Account(Receiver, 0m), UtcNow);

        // Act & Assert
        payment.Repeat(OriginalInstruction.From("<CdtTrfTxInf>other</CdtTrfTxInf>"), UtcNow.AddMinutes(1)).ShouldBe(RepeatedOrderOutcome.ConflictingContent);
    }

    [Fact]
    public void Repeat_Should_ExpireTheIdentifier_After24Hours()
    {
        // Arrange
        var payment = Payment.Initiate(Order(), Account(Payer, 1000m), Account(Receiver, 0m), UtcNow);

        // Act & Assert
        payment.Repeat(Instruction, UtcNow.AddHours(24).AddSeconds(1)).ShouldBe(RepeatedOrderOutcome.IdentifierExpired);
    }

    [Fact]
    public void IsOverdue_Should_CountFromTheAcceptanceByThePayer()
    {
        // Arrange
        var payment = Payment.Initiate(Order(), Account(Payer, 1000m), Account(Receiver, 0m), UtcNow);
        TimeSpan timeout = TimeSpan.FromSeconds(40);

        // Act & Assert
        payment.AcceptedAtUtc.ShouldBe(AcceptedAtUtc);
        payment.IsOverdue(AcceptedAtUtc.AddSeconds(40), timeout).ShouldBeFalse();
        payment.IsOverdue(AcceptedAtUtc.AddSeconds(41), timeout).ShouldBeTrue();
    }

    [Fact]
    public void IsOverdue_Should_BeFalse_WhenThePaymentIsNoLongerWaiting()
    {
        // Arrange
        PiAccount payer = Account(Payer, 1000m);
        PiAccount receiver = Account(Receiver, 0m);
        var payment = Payment.Initiate(Order(), payer, receiver, UtcNow);
        payment.Settle(payer, receiver, UtcNow);

        // Act & Assert
        payment.IsOverdue(UtcNow.AddMinutes(5), TimeSpan.FromSeconds(40)).ShouldBeFalse();
    }

    [Fact]
    public void RejectBySettlementTimeout_Should_ReleaseTheAmountWithAb03()
    {
        // Arrange
        PiAccount payer = Account(Payer, 1000m);
        var payment = Payment.Initiate(Order(), payer, Account(Receiver, 0m), UtcNow);

        // Act
        var result = payment.RejectBySettlementTimeout(payer, UtcNow.AddSeconds(45));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        ShouldBeRejected(payment, PaymentRejectionReason.SettlementTimeout);
        payment.RejectedAtUtc.ShouldBe(UtcNow.AddSeconds(45));
        payer.Balance.ShouldBe(1000m);
        payer.BlockedAmount.ShouldBe(0m);
    }

    [Fact]
    public void RejectBySettlementTimeout_Should_Fail_WhenThePaymentIsSettled()
    {
        // Arrange
        PiAccount payer = Account(Payer, 1000m);
        PiAccount receiver = Account(Receiver, 0m);
        var payment = Payment.Initiate(Order(), payer, receiver, UtcNow);
        payment.Settle(payer, receiver, UtcNow);

        // Act
        var result = payment.RejectBySettlementTimeout(payer, UtcNow.AddSeconds(45));

        // Assert
        result.Error.ShouldBe(PaymentErrors.NotAwaitingReceiver);
        payment.Status.ShouldBe(PaymentStatus.Settled);
    }

    private static PaymentOrder Order() =>
        new(Identifier, Payer, Payer, Receiver, 100m, PaymentPriority.High, PaymentServiceLevel.Instant, Instruction, AcceptedAtUtc);

    private static PiAccount Account(Ispb ispb, decimal balance) => PiAccount.Open(ispb, balance, active: true, UtcNow);

    private static void ShouldBeRejected(Payment payment, PaymentRejectionReason reason)
    {
        payment.Status.ShouldBe(PaymentStatus.Rejected);
        payment.RejectionReason.ShouldBe(reason);
        payment.RejectedAtUtc.ShouldNotBeNull();
    }
}
