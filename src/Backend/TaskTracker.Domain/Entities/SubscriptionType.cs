using System.ComponentModel.DataAnnotations.Schema;

namespace TaskTracker.Domain.Entities;

[Table("SubscriptionTypes")]
public class SubscriptionType
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string PriceId { get; set; }
}
