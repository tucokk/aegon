using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.Features.SimulatedPsp;

// The PSP on the other side of the Aegon: it answers the payment orders it receives and sends its own
internal sealed class SimulatedPspOptions
{
    public const string SectionName = "Bacen:SimulatedPsp";

    public string Ispb { get; init; } = null!;
    public PayerOptions Payer { get; init; } = new();
    public RejectionRuleOptions[] Rejections { get; init; } = [];

    // Null when no rule matches: the order is accepted
    public PaymentRejectionReason? FindRejection(string account, string? agency) =>
        Array.Find(Rejections, r => r.Matches(account, agency))?.Reason;
}

internal sealed class PayerOptions
{
    public string Name { get; init; } = null!;
    public string Document { get; init; } = null!;
    public string? Agency { get; init; }
    public string Account { get; init; } = null!;
    public AccountType AccountType { get; init; } = AccountType.Checking;
}

// Without an agency the rule matches the account in any agency
internal sealed class RejectionRuleOptions
{
    public string Account { get; init; } = null!;
    public string? Agency { get; init; }
    public PaymentRejectionReason Reason { get; init; }

    public bool Matches(string account, string? agency) =>
        Account == account && (Agency is null || Agency == agency);
}
