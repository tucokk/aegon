using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Messages;

public static class InboundMessageErrors
{
    public static Error IspbInvalid => Error.Validation(
        "InboundMessages.IspbInvalid",
        $"The ISPB must have {InboundMessage.IspbLength} digits.");

    public static Error MessagesRequired => Error.Validation(
        "InboundMessages.MessagesRequired",
        "At least one message must be sent.");

    public static Error TooManyMessages => Error.Validation(
        "InboundMessages.TooManyMessages",
        $"At most {InboundMessage.MaxPerRequest} messages can be sent in one request.");

    public static Error AlreadyProcessed => Error.Conflict(
        "InboundMessages.AlreadyProcessed",
        "The message was already processed.");

    public static Error ContentRequired => Error.Validation(
        "InboundMessages.ContentRequired",
        "A message cannot be empty.");
}
