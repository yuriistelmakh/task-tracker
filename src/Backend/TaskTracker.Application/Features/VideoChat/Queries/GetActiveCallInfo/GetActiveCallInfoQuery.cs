using MediatR;
using TaskTracker.Domain.DTOs.VideoChat;

namespace TaskTracker.Application.Features.VideoChat.Queries.GetActiveCallInfo;

public class GetActiveCallInfoQuery : IRequest<ActiveCallInfoDto>
{
    public int BoardId { get; set; }
}
