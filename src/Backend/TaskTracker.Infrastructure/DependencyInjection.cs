using Azure.Storage.Blobs;
using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.KernelMemory;
using StackExchange.Redis;
using Stripe;
using System;
using TaskTracker.Application.Interfaces.AIChat;
using TaskTracker.Application.Interfaces.Auth;
using TaskTracker.Application.Interfaces.BlobStorage;
using TaskTracker.Application.Interfaces.Redis;
using TaskTracker.Application.Interfaces.ServiceBus;
using TaskTracker.Application.Interfaces.SignalR;
using TaskTracker.Application.Interfaces.Subscriptions;
using TaskTracker.Application.Interfaces.VideoCall;
using TaskTracker.Infrastructure.AIChat;
using TaskTracker.Infrastructure.Archivation;
using TaskTracker.Infrastructure.Auth;
using TaskTracker.Infrastructure.BlobStorage;
using TaskTracker.Infrastructure.Realtime;
using TaskTracker.Infrastructure.Redis;
using TaskTracker.Infrastructure.Subscriptions;
using TaskTracker.Infrastructure.WebRtc;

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
        services.AddScoped<ISubscriptionService, StripeSubscriptionService>();
        services.AddSingleton<IVideoChatService, VideoChatService>();

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(configuration.GetConnectionString("DefaultConnection")));

        services.AddHangfireServer();

        var kmConfig = configuration.GetSection("KernelMemory");

        var memory = new KernelMemoryBuilder(services)
            .WithAzureOpenAITextGeneration(new AzureOpenAIConfig
            {
                Endpoint = kmConfig["Service:Endpoint"],
                APIKey = kmConfig["Service:APIKey"],
                Deployment = kmConfig["Service:Deployment"],
                Auth = AzureOpenAIConfig.AuthTypes.APIKey,
                MaxTokenTotal = 16384
            })
            .WithAzureOpenAITextEmbeddingGeneration(new AzureOpenAIConfig
            {
                Endpoint = kmConfig["Embedding:Endpoint"],
                APIKey = kmConfig["Embedding:APIKey"],
                Deployment = kmConfig["Embedding:Deployment"],
                Auth = AzureOpenAIConfig.AuthTypes.APIKey
            })
            .WithAzureAISearchMemoryDb(new AzureAISearchConfig
            {
                Endpoint = kmConfig["MemoryDb:Endpoint"],
                APIKey = kmConfig["MemoryDb:APIKey"],
                Auth = AzureAISearchConfig.AuthTypes.APIKey
            })
            .WithAzureBlobsDocumentStorage(new AzureBlobsConfig
            {
                Auth = AzureBlobsConfig.AuthTypes.ConnectionString,
                ConnectionString = configuration["ConnectionStrings:AzureStorage"],
                Container = "ai-memories"
            })
            .WithSearchClientConfig(new SearchClientConfig
            {
                MaxMatchesCount = 10,
                AnswerTokens = 1000
            })
            .Build<MemoryServerless>();

        services.AddSingleton<IKernelMemory>(memory);
        services.AddScoped<IAiFaqService, AiFaqService>();

        services.AddSingleton<IConnectionMultiplexer>(sp => ConnectionMultiplexer.Connect(configuration.GetConnectionString("Redis")!));
        services.AddScoped<ICacheService, RedisCacheService>();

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
