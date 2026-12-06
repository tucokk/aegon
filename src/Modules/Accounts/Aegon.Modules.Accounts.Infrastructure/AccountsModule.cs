using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Infrastructure.Data;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Accounts.Application.Abstractions.AccountNumber;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Infrastructure.AccountNumbers;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Aegon.Modules.Accounts.Infrastructure.Outbox;

namespace Aegon.Modules.Accounts.Infrastructure;

public static class AccountsModule
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAccountsModule(IConfiguration configuration)
        {
            services.AddDomainEventHandlers();
            services.AddAccountsInfrastructure(configuration);
            services.AddEndpoints(Presentation.AssemblyReference.Assembly);

            return services;
        }

        private void AddAccountsInfrastructure(IConfiguration configuration)
        {
            services.AddDbContext<AccountsDbContext>((sp, options) =>
                options
                    .UseNpgsql(
                        configuration.GetConnectionString("Database"),
                        npgsqlOptions => npgsqlOptions
                            .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Accounts))
                    .AddInterceptors(
                        sp.GetRequiredService<InsertOutboxMessagesInterceptor>(),
                        sp.GetRequiredService<VersionInterceptor>())
                    .UseSnakeCaseNamingConvention());

            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AccountsDbContext>());
            services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AccountsDbContext>());

            // TODO: replace with the PostgreSQL sequence implementation.
            services.AddSingleton<IAccountNumberSequenceResolver, TemporaryAccountNumberSequenceResolver>();

            services.Configure<OutboxOptions>(configuration.GetSection("Accounts:Outbox"));
            services.ConfigureOptions<ConfigureProcessOutboxJob>();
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
    }
}
