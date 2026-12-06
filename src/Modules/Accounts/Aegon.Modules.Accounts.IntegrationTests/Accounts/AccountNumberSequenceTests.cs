using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.AccountNumbers;
using Aegon.Modules.Accounts.Application.Accounts.OpenAccount;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.IntegrationTests.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class AccountNumberSequenceTests(IntegrationTestWebAppFactory factory) : PersistenceTestBase(factory)
{
    private sealed record SequenceDefinition(long MinValue, long MaxValue, bool Cycle, long Increment);

    [Fact]
    public async Task Sequence_Should_BeBoundedToTheAccountNumberRange_WithoutCycle()
    {
        // Act
        using IServiceScope scope = CreateScope();
        SequenceDefinition definition = await Db(scope).Database
            .SqlQuery<SequenceDefinition>($"""
                SELECT min_value, max_value, cycle, increment_by AS increment
                FROM pg_sequences
                WHERE schemaname = 'accounts' AND sequencename = 'account_number_seq'
                """)
            .SingleAsync();

        // Assert
        definition.MinValue.ShouldBe(1);
        definition.MaxValue.ShouldBe(99_999_999);
        definition.Cycle.ShouldBeFalse();
        definition.Increment.ShouldBe(1);
    }

    [Fact]
    public async Task ResolveNext_Should_ReturnIncreasingValues_ThatFormAValidAccountNumber()
    {
        // Act
        long first = await ResolveAsync();
        long second = await ResolveAsync();

        // Assert
        second.ShouldBeGreaterThan(first);
        first.ShouldBeGreaterThanOrEqualTo(1);
        AccountNumber.Create(first).IsSuccess.ShouldBeTrue();
        AccountNumber.Create(second).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task ResolveNext_Should_NeverRepeat_WhenCalledConcurrently()
    {
        // Act
        long[] values = await Task.WhenAll(Enumerable.Range(0, 30).Select(_ => ResolveAsync()));

        // Assert
        values.Distinct().Count().ShouldBe(values.Length);
    }

    [Fact]
    public async Task OpenAccount_Should_GiveDistinctNumbers_WhenOpenedConcurrently()
    {
        // Arrange
        Guid[] customerIds = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => SeedCustomerAsync()));

        // Act
        Result<OpenAccountCommandResponse>[] results = await Task.WhenAll(
            customerIds.Select(id => SendAsync(new OpenAccountCommand(id))));

        // Assert
        results.ShouldAllBe(result => result.IsSuccess);
        results.Select(result => result.Value.AccountNumber.Sequence + result.Value.AccountNumber.Digit)
            .Distinct()
            .Count()
            .ShouldBe(results.Length);
    }

    private async Task<long> ResolveAsync()
    {
        using IServiceScope scope = CreateScope();

        return await scope.ServiceProvider
            .GetRequiredService<IAccountNumberSequenceResolver>()
            .ResolveNextAsync(CancellationToken.None);
    }

    private async Task<Result<OpenAccountCommandResponse>> SendAsync(OpenAccountCommand command)
    {
        using IServiceScope scope = CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command);
    }
}
