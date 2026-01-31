using MediatR;
using System.Threading;
using System.Threading.Tasks;
using TaskTracker.Application.Features.Boards.Commands.ScheduleBoardArchivation;
using TaskTracker.Application.Interfaces.Repositories;
using TaskTracker.Application.Interfaces.ServiceBus;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Infrastructure.Archivation;

public class ArchiveHangfireJob
{
    private readonly IMediator _mediator;

    public ArchiveHangfireJob(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task RunAsync() 
    {
        await _mediator.Send(new ScheduleBoardArchivationCommand());
    }
}
