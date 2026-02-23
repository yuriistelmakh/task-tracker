using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.VideoCall;
using TaskTracker.Domain.DTOs.VideoChat;

namespace TaskTracker.Infrastructure.WebRtc;

// Will switch to Redis
public class VideoChatService : IVideoChatService
{
    private readonly ConcurrentDictionary<int, ConcurrentDictionary<string, int>> _chats = new();
    private readonly ConcurrentDictionary<string, VideoConnectionInfo> _connections = new();

    public Task UserJoinedAsync(int boardId, int userId, string connectionId, bool isMicrophoneOn, bool isCameraOn)
    {
        var users = _chats.GetOrAdd(boardId, _ => new());
        users[connectionId] = userId;
        _connections[connectionId] = new VideoConnectionInfo
        {
            BoardId = boardId,
            IsCameraOn = isCameraOn,
            IsMicrophoneOn = isMicrophoneOn,
            UserId = userId,
        };

        return Task.CompletedTask;
    }

    public Task UserLeftAsync(int boardId, int userId, string connectionId)
    {
        if (_chats.TryGetValue(boardId, out var users))
        {
            users.TryRemove(connectionId, out _);

            if (users.IsEmpty)
            {
                _chats.TryRemove(boardId, out _);
            }
        }

        _connections.TryRemove(connectionId, out _);

        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<int>> GetUsersAsync(int boardId)
    {
        if (_chats.TryGetValue(boardId, out var users))
        {
            return Task.FromResult<IReadOnlyCollection<int>>(
                users.Values.Distinct().ToList());
        }

        return Task.FromResult<IReadOnlyCollection<int>>(new List<int>());
    }

        public Task<IReadOnlyCollection<VideoParticipantDto>> GetParticipantsAsync(int boardId)
        {
            if (_chats.TryGetValue(boardId, out var users))
            {
                var participants = users.Keys
                    .Select(connId => _connections.TryGetValue(connId, out var info) 
                        ? new VideoParticipantDto 
                        { 
                            UserId = info.UserId, 
                            IsCameraOn = info.IsCameraOn, 
                            IsMicrophoneOn = info.IsMicrophoneOn 
                        } 
                        : null)
                    .Where(info => info != null)
                    .ToList();

                return Task.FromResult<IReadOnlyCollection<VideoParticipantDto>>(participants!);
            }

            return Task.FromResult<IReadOnlyCollection<VideoParticipantDto>>(new List<VideoParticipantDto>());
        }

        public Task<string?> GetConnectionIdAsync(int boardId, int userId)
        {
            if (_chats.TryGetValue(boardId, out var users))
            {
                var connectionId = users.FirstOrDefault(kvp => kvp.Value == userId).Key;
                return Task.FromResult<string?>(connectionId);
            }

            return Task.FromResult<string?>(null);
        }

        public Task<(int BoardId, int UserId)?> GetParticipantByConnectionIdAsync(string connectionId)
        {
            if (_connections.TryGetValue(connectionId, out var info))
            {
                return Task.FromResult<(int BoardId, int UserId)?>((info.BoardId, info.UserId));
            }
            return Task.FromResult<(int BoardId, int UserId)?>(null);
        }

        public Task UpdateMediaStateAsync(string connectionId, bool? isCameraOn, bool? isMicrophoneOn)
        {
            if (_connections.TryGetValue(connectionId, out var info))
            {
                var updated = new VideoConnectionInfo
                {
                    BoardId = info.BoardId,
                    UserId = info.UserId,
                    IsCameraOn = isCameraOn ?? info.IsCameraOn,
                    IsMicrophoneOn = isMicrophoneOn ?? info.IsMicrophoneOn
                };
                _connections[connectionId] = updated;
            }

            return Task.CompletedTask;
        }

        public async Task<int?> OnDisconnectedAsync(string connectionId)
        {
            if (_connections.TryGetValue(connectionId, out var info))
            {
                await UserLeftAsync(info.BoardId, info.UserId, connectionId);
                return info.BoardId;
            }

            return null;
        }
    }