namespace Aegon.Modules.Bacen.Features.PiAccounts;

// The acervo does not model how a PI account is funded (STR): the participants and their balances come from configuration
internal sealed class PiAccountOptions
{
    public const string SectionName = "Bacen:PiAccounts";

    public ParticipantOptions[] Participants { get; init; } = [];
}

internal sealed class ParticipantOptions
{
    public string Ispb { get; init; } = null!;
    public decimal InitialBalance { get; init; }
    public bool Active { get; init; } = true;
}
