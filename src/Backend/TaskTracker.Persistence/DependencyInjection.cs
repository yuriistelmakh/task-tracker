using Dapper;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Application.Interfaces.AIChat;
using TaskTracker.Application.Interfaces.UoW;
using TaskTracker.Domain.Enums;
using TaskTracker.Persistence.UoW;

namespace TaskTracker.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
        return services;
    }
}
