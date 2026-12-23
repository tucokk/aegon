using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Features.SimulatedPsp;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.UnitTests.Features.SimulatedPsp;

public sealed class SimulatedPspOptionsTests
{
    [Theory]
    [InlineData("999001", "0001", PaymentRejectionReason.InvalidReceiverAccount)]
    [InlineData("999001", null, PaymentRejectionReason.InvalidReceiverAccount)]
    [InlineData("999002", "0001", PaymentRejectionReason.ClosedReceiverAccount)]
    [InlineData("999002", "0002", null)]
    [InlineData("123456", "0001", null)]
    public void FindRejection_Should_MatchTheAccountAndTheAgencyOfTheRule(string account, string? agency, PaymentRejectionReason? expected)
    {
        // Arrange
        SimulatedPspOptions options = Options(
            new RejectionRuleOptions { Account = "999001", Reason = PaymentRejectionReason.InvalidReceiverAccount },
            new RejectionRuleOptions { Account = "999002", Agency = "0001", Reason = PaymentRejectionReason.ClosedReceiverAccount });

        // Act
        PaymentRejectionReason? reason = options.FindRejection(account, agency);

        // Assert
        reason.ShouldBe(expected);
    }

    [Fact]
    public void Validate_Should_AcceptAValidConfiguration()
    {
        // Act
        ValidateOptionsResult result = new SimulatedPspOptionsValidator().Validate(null, Options(
            new RejectionRuleOptions { Account = "999001", Reason = PaymentRejectionReason.BlockedReceiverAccount }));

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Theory]
    [InlineData(PaymentRejectionReason.InsufficientFunds)]
    [InlineData(PaymentRejectionReason.UnknownReceiverParticipant)]
    [InlineData(PaymentRejectionReason.SettlementTimeout)]
    public void Validate_Should_Fail_WhenTheReasonIsNotGivenByTheReceiver(PaymentRejectionReason reason)
    {
        // Act
        ValidateOptionsResult result = new SimulatedPspOptionsValidator().Validate(null, Options(
            new RejectionRuleOptions { Account = "999001", Reason = reason }));

        // Assert
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain(reason.ToString());
    }

    [Fact]
    public void Validate_Should_Fail_WhenTheIspbOrThePayerIsInvalid()
    {
        // Arrange
        var options = new SimulatedPspOptions
        {
            Ispb = "123",
            Payer = new PayerOptions { Name = "", Document = "123", Account = "conta-1", Agency = "12345" }
        };

        // Act
        ValidateOptionsResult result = new SimulatedPspOptionsValidator().Validate(null, options);

        // Assert
        result.Failures!.Count().ShouldBe(4);
    }

    private static SimulatedPspOptions Options(params RejectionRuleOptions[] rejections) => new()
    {
        Ispb = "99999020",
        Payer = new PayerOptions
        {
            Name = "Fulano da Silva",
            Document = "70000000000",
            Agency = "3000",
            Account = "500000"
        },
        Rejections = rejections
    };
}
