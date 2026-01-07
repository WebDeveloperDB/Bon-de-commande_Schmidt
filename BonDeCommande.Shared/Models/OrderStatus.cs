namespace BonDeCommande.Shared.Models;

public enum OrderStatus
{
    Pending,
    Preparing,
    Ready,
    Delivered,
    Canceled,
    Blocked
}
