using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.ServiceBus;

namespace TaskTracker.Infrastructure.Archivation;

public class ServiceBusSender : IServiceBusSender
{
    private readonly Azure.Messaging.ServiceBus.ServiceBusSender _sender;

    public ServiceBusSender(IConfiguration configuration)
    {
        var client = new ServiceBusClient(configuration.GetConnectionString("ServiceBus"));
        _sender = client.CreateSender("archivation-queue");
    }

    public async Task SendMessageAsync(int boardId)
    {
        var message = new ServiceBusMessage(boardId.ToString());
        await _sender.SendMessageAsync(message);
    }
}
