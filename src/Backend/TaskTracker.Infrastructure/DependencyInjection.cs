using Azure.Storage.Blobs;
using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using TaskTracker.Application.Interfaces.Auth;
using TaskTracker.Application.Interfaces.BlobStorage;
using TaskTracker.Application.Interfaces.ServiceBus;
using TaskTracker.Application.Interfaces.SignalR;
using TaskTracker.Infrastructure.Archivation;
using TaskTracker.Infrastructure.Auth;
using TaskTracker.Infrastructure.BlobStorage;
using TaskTracker.Infrastructure.Realtime;

namespace TaskTracker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IBoardNotificator, SignalRBoardNotificator>();
        services.AddSingleton<IOnlineBoardUsers, OnlineBoardUsers>();
        services.AddScoped<IBlobStorageService, BlobStorageService>();
        services.AddScoped<IServiceBusSender, ServiceBusSender>();

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(configuration.GetConnectionString("DefaultConnection")));

        services.AddHangfireServer();

        return services;
    }

    public static void UseInfrastructureMiddleware(this WebApplication app)
    {
        app.UseHangfireDashboard();

        var jobManager = app.Services.GetRequiredService<IRecurringJobManager>();

        jobManager.AddOrUpdate<ArchiveHangfireJob>(
            "nightly-archivation-scan",
            job => job.RunAsync(),
            "0 3 * * *",
            new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc }
            );
    }
}
