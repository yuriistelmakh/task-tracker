using Microsoft.AspNetCore.SignalR;
using System;
using System.Linq;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.VideoCall;

namespace TaskTracker.Infrastructure.WebRtc;

public class VideoChatHub : Hub
{
    private readonly IVideoChatService _videoChatService;

    public VideoChatHub(IVideoChatService videoChatService)
    {
        _videoChatService = videoChatService;
    }

    public async Task JoinChat(int boardId, int userId, bool isMicrophoneOn, bool isCameraOn)
    {
        var connectionId = Context.ConnectionId;

        await _videoChatService.UserJoinedAsync(boardId, userId, connectionId, isMicrophoneOn, isCameraOn);
        await Groups.AddToGroupAsync(connectionId, boardId.ToString());

        var existingParticipants = await _videoChatService.GetParticipantsAsync(boardId);
        var otherParticipants = existingParticipants.Where(p => p.UserId != userId).ToList();

        await Clients.Caller.SendAsync("ExistingParticipants", otherParticipants);
        await Clients.OthersInGroup(boardId.ToString())
            .SendAsync("UserJoined", new { UserId = userId, IsCameraOn = isCameraOn, IsMicrophoneOn = isMicrophoneOn });
    }

    public async Task SendSignal(int boardId, int toUserId, string type, string payload)
    {
        var fromConnectionId = Context.ConnectionId;
        var fromParticipant = await _videoChatService.GetParticipantByConnectionIdAsync(fromConnectionId);

        if (fromParticipant == null) return;

        var toConnectionId = await _videoChatService.GetConnectionIdAsync(boardId, toUserId);

        if (!string.IsNullOrEmpty(toConnectionId))
        {
            await Clients.Client(toConnectionId)
                .SendAsync("ReceiveSignal", new { FromUserId = fromParticipant.Value.UserId, Type = type, Payload = payload });
        }
    }

    public async Task UpdateMediaState(int boardId, bool? isCameraOn, bool? isMicrophoneOn)
    {
        var connectionId = Context.ConnectionId;
        var participant = await _videoChatService.GetParticipantByConnectionIdAsync(connectionId);

        if (participant == null) return;

        await _videoChatService.UpdateMediaStateAsync(connectionId, isCameraOn, isMicrophoneOn);

        var updatedParticipant = await _videoChatService.GetParticipantByConnectionIdAsync(connectionId);
        if (updatedParticipant == null) return;

        var participants = await _videoChatService.GetParticipantsAsync(boardId);
        var currentState = participants.FirstOrDefault(p => p.UserId == updatedParticipant.Value.UserId);

        if (currentState != null)
        {
            await Clients.OthersInGroup(boardId.ToString())
                .SendAsync("MediaStateChanged", new { UserId = updatedParticipant.Value.UserId, IsCameraOn = currentState.IsCameraOn, IsMicrophoneOn = currentState.IsMicrophoneOn });
        }
    }

    public async Task LeaveChat(int boardId, int userId)
    {
        var connectionId = Context.ConnectionId;
        await _videoChatService.UserLeftAsync(boardId, userId, connectionId);
        await Groups.RemoveFromGroupAsync(connectionId, boardId.ToString());

        await Clients.OthersInGroup(boardId.ToString()).SendAsync("UserLeft", userId);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var participant = await _videoChatService.GetParticipantByConnectionIdAsync(Context.ConnectionId);

        if (participant != null)
        {
            await LeaveChat(participant.Value.BoardId, participant.Value.UserId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
