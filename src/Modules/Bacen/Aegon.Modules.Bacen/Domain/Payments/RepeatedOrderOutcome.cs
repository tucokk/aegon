namespace Aegon.Modules.Bacen.Domain.Payments;

public enum RepeatedOrderOutcome
{
    StillInProgress,
    RepeatResponse,
    ConflictingContent,
    IdentifierExpired
}
