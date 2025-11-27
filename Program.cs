using MailUserFoldersQueryFunctionApp.Infrastructure;
using MailUserFoldersQueryFunctionApp.Interfaces;
using MailUserFoldersQueryFunctionApp.Middleware;
using MailUserFoldersQueryFunctionApp.Services;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.IO;

var builder = FunctionsApplication.CreateBuilder(args);

builder.Configuration
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("local.settings.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

builder.Services.AddScoped<IDbConnectionFactory, DbConnectionFactory>();
builder.Services.AddScoped<ICustomTelemetry, AzureAppInsightsTelemetry>();
builder.Services.AddScoped<IOrgUserRepository, OrgUserRepository>();
builder.Services.AddScoped<IMailFolderRepository, MailFolderRepository>();

builder.Services.AddHttpClient();
builder.Services.AddSingleton<TelemetryClient>();
builder.Services.AddSingleton<ITelemetryInitializer, OperationCorrelationTelemetryInitializer>();
builder.Services.AddCustomMiddlewares(builder.Configuration);

builder.Services.AddLogging(lb =>
{
    lb.AddConsole();
    lb.AddApplicationInsights();
});

builder.ConfigureFunctionsWebApplication(app =>
{
    app.UseCustomMiddlewares(builder.Configuration);
});

builder.Build().Run();