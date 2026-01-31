using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Domain.Entities;

public class ArchivationLog
{
    public string id { get; set; } = Guid.NewGuid().ToString();

    public int BoardId { get; set; }

    public ArchivationCompletionStatus Status { get; set; }

    public DateTime Timestamp { get; set; }

    public string? BlobUrl { get; set; }

    public string? ErrorMessage { get; set; }
}
