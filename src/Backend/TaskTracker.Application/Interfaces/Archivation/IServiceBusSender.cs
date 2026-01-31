using System.Threading.Tasks;

namespace TaskTracker.Application.Interfaces.ServiceBus;

public interface IServiceBusSender
{
    Task SendMessageAsync(int boardId);
}
