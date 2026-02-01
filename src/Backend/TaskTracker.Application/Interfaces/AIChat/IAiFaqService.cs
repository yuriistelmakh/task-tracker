using System.Threading.Tasks;

namespace TaskTracker.Application.Interfaces.AIChat;

public interface IAiFaqService
{
    Task SeedFaqTestDataAsync();

    Task<string> AskAsync(string question);
}
