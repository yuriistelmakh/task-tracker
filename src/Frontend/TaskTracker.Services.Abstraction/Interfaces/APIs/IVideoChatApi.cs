using Refit;
using TaskTracker.Domain.DTOs.VideoChat;

namespace TaskTracker.Services.Abstraction.Interfaces.APIs;

public interface IVideoChatApi
{
    [Get("/api/boards/{boardId}/videochat/info")]
    Task<IApiResponse<ActiveCallInfoDto>> GetActiveCallInfoAsync(int boardId);

    [Get("/api/boards/{boardId}/videochat/participants")]
    Task<IApiResponse<IReadOnlyCollection<VideoParticipantDto>>> GetParticipantsAsync(int boardId);
}
