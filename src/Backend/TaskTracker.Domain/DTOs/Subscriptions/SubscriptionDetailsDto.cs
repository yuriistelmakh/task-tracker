using System;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Domain.DTOs.Subscriptions;

public class SubscriptionDetailsDto
{
    public SubscriptionType Type { get; set; }
    public SubscriptionStatus Status { get; set; }
    public DateTime? CurrentPeriodEnd { get; set; }
}
