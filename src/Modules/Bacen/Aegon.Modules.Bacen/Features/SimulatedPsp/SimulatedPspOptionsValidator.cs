using Aegon.Modules.Bacen.Domain.Payments;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.SimulatedPsp;

// Checked at startup: a wrong configuration would only show up as a message refused by the SPI
internal sealed class SimulatedPspOptionsValidator : IValidateOptions<SimulatedPspOptions>
{
    public ValidateOptionsResult Validate(string? name, SimulatedPspOptions options)
    {
        var failures = new List<string>();

        if (!Domain.Ispb.IsValid(options.Ispb))
        {
            failures.Add($"{SimulatedPspOptions.SectionName}:Ispb must be a valid ISPB.");
        }

        PayerOptions payer = options.Payer;
        if (string.IsNullOrWhiteSpace(payer.Name) || payer.Name.Length > UserAccountFormats.MaxNameLength)
        {
            failures.Add($"Payer:Name must have from 1 to {UserAccountFormats.MaxNameLength} characters.");
        }

        if (!UserAccountFormats.IsDocument(payer.Document))
        {
            failures.Add("Payer:Document must be a CPF or a CNPJ.");
        }

        if (!UserAccountFormats.IsAccount(payer.Account) || !UserAccountFormats.IsAgency(payer.Agency))
        {
            failures.Add("Payer:Account and Payer:Agency do not follow the pacs.008 formats.");
        }

        foreach (RejectionRuleOptions rule in options.Rejections)
        {
            if (!UserAccountFormats.IsAccount(rule.Account) || !UserAccountFormats.IsAgency(rule.Agency))
            {
                failures.Add($"The rejection rule of account '{rule.Account}' does not follow the pacs.008 formats.");
            }

            if (!ReceiverRejectionReasons.All.Contains(rule.Reason))
            {
                failures.Add($"{rule.Reason} is not a reason the receiver participant can give.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
