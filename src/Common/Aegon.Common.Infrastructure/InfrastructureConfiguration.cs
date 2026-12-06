using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Quartz;
using Aegon.Common.Application.Caching;
using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Data;
using Aegon.Common.Application.EventBus;
using Aegon.Common.Infrastructure.Caching;
using Aegon.Common.Infrastructure.Clock;
using Aegon.Common.Infrastructure.Data;
using Aegon.Common.Infrastructure.Outbox;
using StackExchange.Redis;

namespace Aegon.Common.Infrastructure;

public static class InfrastructureConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddInfrastructure(
            Action<IRegistrationConfigurator>[] moduleConfigureConsumers,
            string databaseConnectionString, 
            string redisConnectionString)
        {
            NpgsqlDataSource npgsqlDataSource = new NpgsqlDataSourceBuilder(databaseConnectionString).Build();
            services.TryAddSingleton(npgsqlDataSource);

            services.AddScoped<IDbConnectionFactory, DbConnectionFactory>();
            
            services.TryAddSingleton<InsertOutboxMessagesInterceptor>();
            services.TryAddSingleton<VersionInterceptor>();

            services.TryAddSingleton<IDateTimeProvider, DateTimeProvider>();

            services.AddQuartz();

            services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);
            
            try
            {
                IConnectionMultiplexer connectionMultiplexer = ConnectionMultiplexer.Connect(redisConnectionString);
                services.TryAddSingleton(connectionMultiplexer);

                services.AddStackExchangeRedisCache(options =>
                    options.ConnectionMultiplexerFactory = () => Task.FromResult(connectionMultiplexer));
            }
            catch
            {
                services.AddDistributedMemoryCache();
            }
            
            services.TryAddSingleton<ICacheService, CacheService>();
            
            services.TryAddSingleton<IEventBus, EventBus.EventBus>();

            services.AddMassTransit(configure =>
            {
                foreach (Action<IRegistrationConfigurator> configureConsumer in moduleConfigureConsumers)
                {
                    configureConsumer(configure);
                }
                
                configure.SetKebabCaseEndpointNameFormatter();

                configure.UsingInMemory((context, cfg) =>
                {
                    cfg.ConfigureEndpoints(context);
                });
            });
            
            return services;
        }
    }
}