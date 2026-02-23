using TaskTracker.Domain;
using TaskTracker.Domain.DTOs.VideoChat;
using TaskTracker.Services.Abstraction.Interfaces.APIs;
using TaskTracker.Services.Abstraction.Interfaces.Services;

namespace TaskTracker.Services;

public class VideoChatService : IVideoChatService
{
    private readonly IVideoChatApi _videoChatApi;

    public VideoChatService(IVideoChatApi videoChatApi)
    {
        _videoChatApi = videoChatApi;
    }

        public async Task<Result<ActiveCallInfoDto>> GetActiveCallInfoAsync(int boardId)
        {
            var result = await _videoChatApi.GetActiveCallInfoAsync(boardId);

            return result.IsSuccessStatusCode
                ? Result<ActiveCallInfoDto>.Success(result.Content!)
                : Result<ActiveCallInfoDto>.Failure(result.Error?.Content ?? "Failed to get active call info");
        }

        public async Task<Result<IReadOnlyCollection<VideoParticipantDto>>> GetParticipantsAsync(int boardId)
        {
            var result = await _videoChatApi.GetParticipantsAsync(boardId);

            return result.IsSuccessStatusCode
                ? Result<IReadOnlyCollection<VideoParticipantDto>>.Success(result.Content!)
                : Result<IReadOnlyCollection<VideoParticipantDto>>.Failure(result.Error?.Content ?? "Failed to get participants");
        }
    }
