namespace Aegon.Modules.Bacen.Application.Abstractions.Messages;

// Why a message was refused, in the words the sender receives back
internal sealed record MessageRejection(
    string Reason,
    string? Location, 
    string? Description,
    string? AdditionalData = null);
