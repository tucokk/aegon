using System.Text.RegularExpressions;

namespace Aegon.Modules.Bacen.Features.SimulatedPsp;

// Formats of the pacs.008 for the account of a Pix user (PICpfCnpj, ContaUsuarioType and Max4Numeric)
internal static class UserAccountFormats
{
    public const int MaxNameLength = 140;
    public const int MaxDescriptionLength = 140;

    private static readonly Regex Document = new("^([0-9]{11}|[0-9A-Z]{12}[0-9]{2})$", RegexOptions.Compiled);
    private static readonly Regex Account = new("^[0-9A-Z]{1,20}$", RegexOptions.Compiled);
    private static readonly Regex Agency = new("^[0-9]{1,4}$", RegexOptions.Compiled);

    public static bool IsDocument(string? value) => 
        value is not null && Document.IsMatch(value);

    public static bool IsAccount(string? value) => 
        value is not null && Account.IsMatch(value);

    public static bool IsAgency(string? value) => 
        value is null || Agency.IsMatch(value);
}
