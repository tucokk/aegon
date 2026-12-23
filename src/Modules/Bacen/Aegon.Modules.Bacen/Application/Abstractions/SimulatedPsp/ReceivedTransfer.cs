namespace Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;

internal sealed record ReceivedTransfer(string EndToEndId, string ReceiverAccount, string? ReceiverAgency);
