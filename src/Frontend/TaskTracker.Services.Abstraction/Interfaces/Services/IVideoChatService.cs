using TaskTracker.Domain;
using TaskTracker.Domain.DTOs.VideoChat;

namespace TaskTracker.Services.Abstraction.Interfaces.Services;

public interface IVideoChatService
{
    Task<Result<ActiveCallInfoDto>> GetActiveCallInfoAsync(int boardId);
    Task<Result<IReadOnlyCollection<VideoParticipantDto>>> GetParticipantsAsync(int boardId);
}
