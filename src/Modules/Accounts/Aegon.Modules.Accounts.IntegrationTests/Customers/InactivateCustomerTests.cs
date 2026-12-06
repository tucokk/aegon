using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Customers.InactivateCustomer;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.IntegrationTests.Persistence;
using Aegon.Modules.Accounts.Infrastructure.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests.Customers;

public sealed class InactivateCustomerTests(IntegrationTestWebAppFactory factory) : PersistenceTestBase(factory)
{
    [Fact]
    public async Task Inactivate_Should_PersistInactiveStatus_WhenCustomerIsActive()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();

        // Act
        Result result = await SendAsync(new InactivateCustomerCommand(customerId));

        // Assert
        result.IsSuccess.ShouldBeTrue();

        Customer customer = await LoadAsync(customerId);
        customer.Status.ShouldBe(CustomerStatus.Inactive);
        customer.InactivatedAtUtc.ShouldNotBeNull();
        customer.UpdatedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public async Task Inactivate_Should_ReturnNotFound_WhenCustomerDoesNotExist()
    {
        // Arrange
        Guid customerId = Guid.NewGuid();

        // Act
        Result result = await SendAsync(new InactivateCustomerCommand(customerId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NotFound(customerId));
    }

    [Fact]
    public async Task Inactivate_Should_ReturnConflict_WhenCustomerIsAlreadyInactive()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();
        (await SendAsync(new InactivateCustomerCommand(customerId))).IsSuccess.ShouldBeTrue();
        DateTime? inactivatedAt = (await LoadAsync(customerId)).InactivatedAtUtc;

        // Act
        Result result = await SendAsync(new InactivateCustomerCommand(customerId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.AlreadyInactive);
        (await LoadAsync(customerId)).InactivatedAtUtc.ShouldBe(inactivatedAt);
    }

    [Fact]
    public async Task Inactivate_Should_ReturnNotFound_WhenCustomerIsSoftDeleted()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();
        using (IServiceScope scope = CreateScope())
        {
            await Db(scope).Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE accounts.customers SET deleted = true WHERE id = {customerId}");
        }

        // Act
        Result result = await SendAsync(new InactivateCustomerCommand(customerId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NotFound(customerId));
    }

    private async Task<Result> SendAsync(InactivateCustomerCommand command)
    {
        using IServiceScope scope = CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command);
    }

    private async Task<Customer> LoadAsync(Guid customerId)
    {
        using IServiceScope scope = CreateScope();

        return await Db(scope).Customers.SingleAsync(c => c.Id == customerId);
    }
}
