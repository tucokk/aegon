using Aegon.Modules.Bacen.Domain;

namespace Aegon.Modules.Bacen.Application.Abstractions.Messages;

internal interface IMessageValidator
{
    public ValidatedMessage Validate(byte[] content, Ispb ispb);

    // Null when the content is not a message of the catalog
    public string? IdentifyDefinition(byte[] content);
}
