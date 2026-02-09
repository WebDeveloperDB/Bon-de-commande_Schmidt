namespace BonDeCommande.Shared.Models;

public sealed class OrderSummaryDto
{
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public OrderStatus Status { get; set; }
    public int LineCount { get; set; }
    public string Site { get; set; } = string.Empty;
    public List<string> Sites { get; set; } = new();
    public string PreparationPost { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string Comment { get; set; } = string.Empty;
    public List<string> ProductionPosts { get; set; } = new();
}
