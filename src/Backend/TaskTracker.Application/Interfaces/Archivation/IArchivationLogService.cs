using System.Threading.Tasks;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Interfaces.Archivation;

public interface IArchivationLogService
{
    public Task LogMessage(ArchivationLog logEntry);
}
