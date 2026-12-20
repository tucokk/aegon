using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Aegon.Api.Extensions;
using Aegon.Api.Middleware;
using Aegon.Common.Application;
using Aegon.Common.Infrastructure;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Bacen;
using Aegon.Modules.Example.Infrastructure;
using Aegon.Modules.Accounts.Infrastructure;
using Aegon.Modules.Spi.Infrastructure;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration));

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddOpenApi();

builder.Services.AddApplication([
    Aegon.Modules.Example.Application.AssemblyReference.Assembly,
    Aegon.Modules.Spi.Application.AssemblyReference.Assembly,
    Aegon.Modules.Accounts.Application.AssemblyReference.Assembly,
    Aegon.Modules.Bacen.AssemblyReference.Assembly
]);

string databaseConnectionString = builder.Configuration.GetConnectionString("Database")!;
string redisConnectionString = builder.Configuration.GetConnectionString("Cache")!;

builder.Services.AddInfrastructure(
    [
        ExampleModule.ConfigureConsumers,
        SpiModule.ConfigureConsumers,
        AccountsModule.ConfigureConsumers
    ],
    databaseConnectionString,
    redisConnectionString);

builder.Configuration.AddModuleConfiguration(
    ["example", "spi", "accounts", "bacen"]);

builder.Services.AddHealthChecks()
    .AddNpgSql(databaseConnectionString)
    .AddRedis(redisConnectionString);

builder.Services.AddExampleModule(builder.Configuration);
builder.Services.AddSpiModule(builder.Configuration);
builder.Services.AddAccountsModule(builder.Configuration);
builder.Services.AddBacenModule(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options
        .AddDocument("v1", "Aegon")
        .AddDocument(BacenModule.OpenApiDocumentName, "Bacen (ICOM simulada)"));
    app.ApplyMigrations();
}

app.UseCors();

app.MapEndpoints();
app.MapBacenModule();

app.MapHealthChecks("health", new HealthCheckOptions()
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.UseSerilogRequestLogging();

app.UseExceptionHandler();

app.Run();

// Public and partial so WebApplicationFactory<Program> can reach it from the integration tests.
#pragma warning disable S1118
public partial class Program;
#pragma warning restore S1118
