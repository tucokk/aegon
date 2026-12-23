using Aegon.Modules.Bacen.Domain;

namespace Aegon.Modules.Bacen.Application.Abstractions.Messages;

// Who sent the instruction and how the answer refers back to it
internal sealed record InstructionSource(Ispb Ispb, string Reference);
