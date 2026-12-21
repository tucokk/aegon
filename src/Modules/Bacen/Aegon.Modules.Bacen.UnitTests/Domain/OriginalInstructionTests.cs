using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.UnitTests.Domain;

public sealed class OriginalInstructionTests
{
    [Fact]
    public void From_Should_KeepTheContentAndHashIt()
    {
        // Act
        var instruction = OriginalInstruction.From("<CdtTrfTxInf/>");

        // Assert
        instruction.Content.ShouldBe("<CdtTrfTxInf/>");
        instruction.Hash.Length.ShouldBe(OriginalInstruction.HashLength);
        instruction.ShouldBe(OriginalInstruction.From("<CdtTrfTxInf/>"));
    }

    [Fact]
    public void From_Should_GiveADifferentHash_WhenTheContentChanges()
    {
        // Act
        var first = OriginalInstruction.From("<CdtTrfTxInf>1</CdtTrfTxInf>");
        var second = OriginalInstruction.From("<CdtTrfTxInf>2</CdtTrfTxInf>");

        // Assert
        first.Hash.ShouldNotBe(second.Hash);
    }
}
