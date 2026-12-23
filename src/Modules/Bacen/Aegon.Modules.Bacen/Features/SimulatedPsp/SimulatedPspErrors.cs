using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Features.SimulatedPsp;

internal static class SimulatedPspErrors
{
    public static Error AmountMustBePositive => Error.Validation(
        "SimulatedPsp.AmountMustBePositive",
        "The amount must be greater than zero, with at most two decimal places.");

    public static Error InvalidDocument => Error.Validation(
        "SimulatedPsp.InvalidDocument",
        "The document must be a CPF (11 digits) or a CNPJ (14 characters).");

    public static Error InvalidAccount => Error.Validation(
        "SimulatedPsp.InvalidAccount",
        "The account must have from 1 to 20 digits or capital letters.");

    public static Error InvalidAgency => Error.Validation(
        "SimulatedPsp.InvalidAgency",
        "The agency must have from 1 to 4 digits.");

    // SLRY is not allowed in CdtrAcct (PACS008.xlsx)
    public static Error InvalidReceiverAccountType => Error.Validation(
        "SimulatedPsp.InvalidReceiverAccountType",
        "A salary account cannot receive a Pix.");

    public static Error DescriptionTooLong => Error.Validation(
        "SimulatedPsp.DescriptionTooLong",
        $"The description must have at most {UserAccountFormats.MaxDescriptionLength} characters.");
}
