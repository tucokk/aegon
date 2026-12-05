using FluentAssertions;
using NetArchTest.Rules;

namespace Aegon.Modules.Accounts.ArchitectureTests.Abstractions;

internal static class TestResultExtensions
{
    internal static void ShouldBeSuccessful(this TestResult testResult)
    {
        testResult.FailingTypes?.Should().BeEmpty();
    }
}
