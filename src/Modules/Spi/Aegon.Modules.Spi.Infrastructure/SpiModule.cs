using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Aegon.Common.Application.EventBus;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Spi.Application.Abstractions.Data;
using Aegon.Modules.Spi.Infrastructure.Database;
using Aegon.Modules.Spi.Infrastructure.Inbox;
using Aegon.Modules.Spi.Infrastructure.Outbox;

namespace Aegon.Modules.Spi.Infrastructure;

public static class SpiModule
{
    public static void ConfigureConsumers(IRegistrationConfigurator registrationConfigurator)
    {
        IEnumerable<Type> integrationEvents = Presentation.AssemblyReference.Assembly
            .GetTypes()
            .Where(t => t.IsAssignableTo(typeof(IIntegrationEventHandler)))
            .Select(t => t.GetInterfaces().Single(i => i.IsGenericType).GetGenericArguments().Single())
            .Distinct();

        foreach (Type integrationEvent in integrationEvents)
        {
            registrationConfigurator.AddConsumer(
                typeof(IntegrationEventConsumer<>).MakeGenericType(integrationEvent));
        }
    }

    extension(IServiceCollection services)
    {
        public IServiceCollection AddSpiModule(IConfiguration configuration)
        {
            services.AddDomainEventHandlers();
            services.AddIntegrationEventHandlers();
            services.AddSpiInfrastructure(configuration);
            services.AddEndpoints(Presentation.AssemblyReference.Assembly);

            return services;
        }

        private void AddSpiInfrastructure(IConfiguration configuration)
        {
            services.AddDbContext<SpiDbContext>((sp, options) =>
                options
                    .UseNpgsql(
                        configuration.GetConnectionString("Database"),
                        npgsqlOptions => npgsqlOptions
                            .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Spi))
                    .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>())
                    .UseSnakeCaseNamingConvention());

            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<SpiDbContext>());
            services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<SpiDbContext>());

            services.Configure<OutboxOptions>(configuration.GetSection("Spi:Outbox"));
            services.ConfigureOptions<ConfigureProcessOutboxJob>();

            services.Configure<InboxOptions>(configuration.GetSection("Spi:Inbox"));
            services.ConfigureOptions<ConfigureProcessInboxJob>();
        }

        private void AddDomainEventHandlers()
        {
            Type[] domainEventHandlers = Application.AssemblyReference.Assembly
                .GetTypes()
                .Where(t => t.IsAssignableTo(typeof(IDomainEventHandler)))
                .ToArray();

            foreach (Type domainEventHandler in domainEventHandlers)
            {
                services.TryAddScoped(domainEventHandler);

                Type domainEvent = domainEventHandler
                    .GetInterfaces()
                    .Single(i => i.IsGenericType)
                    .GetGenericArguments()
                    .Single();

                Type closedIdempotentHandler = typeof(IdempotentDomainEventHandler<>).MakeGenericType(domainEvent);

                services.Decorate(domainEventHandler, closedIdempotentHandler);
            }
        }

        private void AddIntegrationEventHandlers()
        {
            Type[] integrationEventHandlers = Presentation.AssemblyReference.Assembly
                .GetTypes()
                .Where(t => t.IsAssignableTo(typeof(IIntegrationEventHandler)))
                .ToArray();

            foreach (Type integrationEventHandler in integrationEventHandlers)
            {
                services.TryAddScoped(integrationEventHandler);

                Type integrationEvent = integrationEventHandler
                    .GetInterfaces()
                    .Single(i => i.IsGenericType)
                    .GetGenericArguments()
                    .Single();

                Type closedIdempotentHandler =
                    typeof(IdempotentIntegrationEventHandler<>).MakeGenericType(integrationEvent);

                services.Decorate(integrationEventHandler, closedIdempotentHandler);
            }
        }
    }
}
