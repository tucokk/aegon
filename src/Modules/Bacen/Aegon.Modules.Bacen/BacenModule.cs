using System.Reflection;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Infrastructure.Jobs;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Features.Catalog;
using Aegon.Modules.Bacen.Features.Failures;
using Aegon.Modules.Bacen.Features.PiAccounts;
using Aegon.Modules.Bacen.Features.SimulatedPsp;
using Aegon.Modules.Bacen.Features.Streams;
using Aegon.Modules.Bacen.Icom;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;
using Aegon.Modules.Bacen.Infrastructure.Messaging;
using Aegon.Modules.Bacen.Infrastructure.Outbox;
using Aegon.Modules.Bacen.Simulator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Aegon.Modules.Bacen;

public static class BacenModule
{
    public const string OpenApiDocumentName = "bacen";

    private const string IcomCorsPolicy = "Bacen.Icom";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddBacenModule(IConfiguration configuration)
        {
            services.AddDomainEventHandlers();
            services.AddBacenInfrastructure(configuration);
            services.AddIcom(configuration);
            services.AddFailures(configuration);
            services.AddSimulatedPsp(configuration);

            return services;
        }

        private void AddBacenInfrastructure(IConfiguration configuration)
        {
            services.AddDbContext<BacenDbContext>((sp, options) =>
                options
                    .UseNpgsql(
                        configuration.GetConnectionString("Database"),
                        npgsqlOptions => npgsqlOptions
                            .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Bacen))
                    .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>())
                    .UseSnakeCaseNamingConvention());

            services.Configure<OutboxOptions>(configuration.GetSection("Bacen:Outbox"));
            services.ConfigureOptions<ConfigureProcessOutboxJob>();
            services.AddJobs(AssemblyReference.Assembly);
        }

        private void AddIcom(IConfiguration configuration)
        {
            services.Configure<IcomOptions>(configuration.GetSection(IcomOptions.SectionName));
            services.Configure<RouteOptions>(options =>
                options.SetParameterPolicy<IspbRouteConstraint>(IspbRouteConstraint.Name));
            services.Configure<CatalogOptions>(configuration.GetSection(CatalogOptions.SectionName));
            services.Configure<StreamOptions>(configuration.GetSection(StreamOptions.SectionName));
            services.Configure<PiAccountOptions>(configuration.GetSection(PiAccountOptions.SectionName));
            services.AddScoped<StreamDelivery>();
            services.AddSingleton<MessageSchemas>();
            services.AddSingleton<IMessageValidator, MessageValidator>();
            services.AddSingleton<IPaymentInstructionReader, Iso20022PaymentInstructionReader>();
            services.AddScoped<IParticipantNotifier, IcomParticipantNotifier>();
            services.AddHostedService<OpenConfiguredPiAccounts>();

            int port = configuration.GetSection(IcomOptions.SectionName).Get<IcomOptions>()?.Port ?? 0;

            // Scalar is served on the API port and calls the ICOM port cross-origin
            services.AddCors(options => options.AddPolicy(IcomCorsPolicy, policy => policy
                .AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod()
                .WithExposedHeaders("PI-ResourceId", "PI-Pull-Next", "Retry-After")));

            services.AddOpenApi(OpenApiDocumentName, options =>
            {
                options.ShouldInclude = description => description.GroupName == OpenApiDocumentName;
                options.AddDocumentTransformer((document, _, _) =>
                {
                    document.Info.Title = "Bacen (ICOM simulada)";
                    document.Servers = [new OpenApiServer { Url = $"http://localhost:{port}" }];

                    return Task.CompletedTask;
                });
            });

            services.AddEndpoints<IIcomEndpoint>();
            services.AddEndpoints<ISimulatorEndpoint>();
        }

        private void AddFailures(IConfiguration configuration)
        {
            services.Configure<FailureOptions>(configuration.GetSection(FailureOptions.SectionName));
            services.AddSingleton<TokenBucket>();
            services.AddSingleton<IMessageCost, Iso20022MessageCost>();
        }

        private void AddSimulatedPsp(IConfiguration configuration)
        {
            services.AddOptions<SimulatedPspOptions>()
                .Bind(configuration.GetSection(SimulatedPspOptions.SectionName))
                .ValidateOnStart();
            
            services.AddSingleton<IValidateOptions<SimulatedPspOptions>, SimulatedPspOptionsValidator>();
            services.AddSingleton<ISimulatedPspMessages, SimulatedPspMessages>();
        }

        private void AddEndpoints<TEndpoint>()
        {
            ServiceDescriptor[] endpoints = AssemblyReference.Assembly
                .DefinedTypes
                .Where(type => type is { IsAbstract: false, IsInterface: false } &&
                               type.IsAssignableTo(typeof(TEndpoint)))
                .Select(type => ServiceDescriptor.Transient(typeof(TEndpoint), type))
                .ToArray();

            services.TryAddEnumerable(endpoints);
        }

        private void AddDomainEventHandlers()
        {
            Type[] domainEventHandlers = AssemblyReference.Assembly
                .GetTypes()
                .Where(t => t is { IsAbstract: false, IsGenericTypeDefinition: false } &&
                            t.IsAssignableTo(typeof(IDomainEventHandler)))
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

    // Before the routing: the ICOM is told apart by its port
    public static IApplicationBuilder UseBacenModule(this IApplicationBuilder app)
    {
        int icomPort = app.ApplicationServices.GetRequiredService<IOptions<IcomOptions>>().Value.Port;

        app.Use(IcomHost.WithPort(icomPort));
        app.UseWhen(
            context => context.Request.Host.Port == icomPort,
            icom => icom.UseStatusCodePages(IcomHost.WriteProblemAsync));

        return app;
    }

    public static IEndpointRouteBuilder MapBacenModule(this IEndpointRouteBuilder app)
    {
        IcomOptions icomOptions = app.ServiceProvider.GetRequiredService<IOptions<IcomOptions>>().Value;

        RouteGroupBuilder port = app.MapGroup(string.Empty)
            .RequireHost($"*:{icomOptions.Port}")
            .RequireCors(IcomCorsPolicy)
            .WithGroupName(OpenApiDocumentName)
            .AddEndpointFilter<IcomExceptionFilter>();

        RouteGroupBuilder icom = port.MapGroup(string.Empty)
            .WithTags("ICOM")
            .AddEndpointFilter<IcomFailureFilter>();
        foreach (IIcomEndpoint endpoint in app.ServiceProvider.GetRequiredService<IEnumerable<IIcomEndpoint>>())
        {
            endpoint.MapEndpoint(icom);
        }

        RouteGroupBuilder simulator = port.MapGroup(string.Empty).WithTags("Simulator");
        foreach (ISimulatorEndpoint endpoint in app.ServiceProvider.GetRequiredService<IEnumerable<ISimulatorEndpoint>>())
        {
            endpoint.MapEndpoint(simulator);
        }

        return app;
    }
}
