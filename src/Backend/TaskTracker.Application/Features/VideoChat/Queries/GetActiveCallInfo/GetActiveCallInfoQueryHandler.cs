using MediatR;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.VideoCall;
using TaskTracker.Domain.DTOs.VideoChat;

namespace TaskTracker.Application.Features.VideoChat.Queries.GetActiveCallInfo;

public class GetActiveCallInfoQueryHandler : IRequestHandler<GetActiveCallInfoQuery, ActiveCallInfoDto>
{
    private readonly IVideoChatService _videoChatService;

    public GetActiveCallInfoQueryHandler(IVideoChatService videoChatService)
    {
        _videoChatService = videoChatService;
    }

    public async Task<ActiveCallInfoDto> Handle(GetActiveCallInfoQuery request, CancellationToken cancellationToken)
    {
        var users = await _videoChatService.GetUsersAsync(request.BoardId);

        return new ActiveCallInfoDto
        {
            HasActiveCall = users.Count > 0,
            ParticipantsCount = users.Count
        };
    }
}
