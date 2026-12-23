namespace Aegon.Modules.Bacen.Application.Abstractions.Messages;

// Reference: how the sender identified the message, when it could be read
internal sealed record ValidatedMessage(string? Definition, string? Reference, MessageRejection? Rejection)
{
    public bool IsValid => Rejection is null;
}
