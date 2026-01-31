using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using System.ComponentModel;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.Archivation;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Infrastructure.Archivation;

public class CosmosLogService : IArchivationLogService
{
    private readonly Microsoft.Azure.Cosmos.Container _container;

    public CosmosLogService(IConfiguration configuration)
    {
        var connectionString = configuration["CosmosDb:ConnectionString"];
        var dbName = configuration["CosmosDb:DatabaseName"];
        var containerName = configuration["CosmosDb:ContainerName"];

        var client = new CosmosClient(connectionString);
        _container = client.GetContainer(dbName, containerName);
    }

    public async Task LogMessage(ArchivationLog logEntry)
    {
        await _container.CreateItemAsync(logEntry, new PartitionKey(logEntry.id));
    }
}
