using System;
using System.ComponentModel.DataAnnotations.Schema;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Domain.Entities;

[Table("Subscriptions")]
public class Subscription
{
    public int Id { get; set; }
    public int UserId { get; set; }

    public required  string StripeCustomerId { get; set; }
    public string? StripeSubscriptionId { get; set; }
    public SubscriptionStatus Status { get; set; } 
    public int SubscriptionTypeId { get; set; }
    public DateTime? CurrentPeriodEnd { get; set; }

    public User User { get; set; } // Навігаційна властивість
    public SubscriptionType SubscriptionType { get; set; }
}
