using System.Collections.Generic;
using System.Threading.Tasks;
using TaskTracker.Domain.DTOs.VideoChat;

namespace TaskTracker.Application.Interfaces.VideoCall;

public interface IVideoChatService
{
    Task<IReadOnlyCollection<int>> GetUsersAsync(int boardId);
    Task<IReadOnlyCollection<VideoParticipantDto>> GetParticipantsAsync(int boardId);
    Task<string?> GetConnectionIdAsync(int boardId, int userId);
    Task<(int BoardId, int UserId)?> GetParticipantByConnectionIdAsync(string connectionId);
    Task<int?> OnDisconnectedAsync(string connectionId);
    Task UserJoinedAsync(int boardId, int userId, string connectionId, bool isMicrophoneOn, bool isCameraOn);
    Task UserLeftAsync(int boardId, int userId, string connectionId);
    Task UpdateMediaStateAsync(string connectionId, bool? isCameraOn, bool? isMicrophoneOn);
}
