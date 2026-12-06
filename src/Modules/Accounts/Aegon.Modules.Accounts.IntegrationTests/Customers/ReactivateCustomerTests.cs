using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Customers.InactivateCustomer;
using Aegon.Modules.Accounts.Application.Customers.ReactivateCustomer;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.IntegrationTests.Persistence;
using Aegon.Modules.Accounts.Infrastructure.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests.Customers;

public sealed class ReactivateCustomerTests(IntegrationTestWebAppFactory factory) : PersistenceTestBase(factory)
{
    [Fact]
    public async Task Reactivate_Should_PersistActiveStatus_WhenCustomerIsInactive()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();
        (await SendAsync(new InactivateCustomerCommand(customerId))).IsSuccess.ShouldBeTrue();

        // Act
        Result result = await SendAsync(new ReactivateCustomerCommand(customerId));

        // Assert
        result.IsSuccess.ShouldBeTrue();

        Customer customer = await LoadAsync(customerId);
        customer.Status.ShouldBe(CustomerStatus.Active);
        customer.InactivatedAtUtc.ShouldBeNull();
        customer.UpdatedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public async Task Reactivate_Should_ReturnNotFound_WhenCustomerDoesNotExist()
    {
        // Arrange
        Guid customerId = Guid.NewGuid();

        // Act
        Result result = await SendAsync(new ReactivateCustomerCommand(customerId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NotFound(customerId));
    }

    [Fact]
    public async Task Reactivate_Should_ReturnFailure_WhenCustomerIsAlreadyActive()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();

        // Act
        Result result = await SendAsync(new ReactivateCustomerCommand(customerId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.InvalidStatus);
        (await LoadAsync(customerId)).Status.ShouldBe(CustomerStatus.Active);
    }

    private async Task<Result> SendAsync(IRequest<Result> command)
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
