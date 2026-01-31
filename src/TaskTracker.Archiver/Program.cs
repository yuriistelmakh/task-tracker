using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TaskTracker.Application.Interfaces.Archivation;
using TaskTracker.Application.Interfaces.BlobStorage;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Infrastructure.Archivation;
using TaskTracker.Infrastructure.BlobStorage;
using TaskTracker.Persistence.UoW;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddScoped<IBlobStorageService, BlobStorageService>();
        services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
        services.AddScoped<IArchivationLogService, CosmosLogService>();
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
    })
    .Build();

host.Run();