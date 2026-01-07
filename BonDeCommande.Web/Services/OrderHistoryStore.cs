using BonDeCommande.Shared.Models;

namespace BonDeCommande.Web.Services;

public sealed class OrderHistoryStore
{
    private readonly List<OrderSummaryDto> _orders = new();
    private int _sequence = 1000;

    public OrderHistoryStore()
    {
        Seed();
    }

    public IReadOnlyList<OrderSummaryDto> Orders => _orders;

    public OrderSummaryDto CreateFromCart(CartState cart)
    {
        var order = new OrderSummaryDto
        {
            OrderNumber = $"BDC-{_sequence}",
            CreatedAt = DateTime.Now,
            Status = OrderStatus.Pending,
            LineCount = cart.Lines.Count,
            Site = cart.Site,
            PreparationPost = cart.PreparationPost,
            RequestedBy = cart.RequestedBy,
            Comment = cart.Comment ?? string.Empty
        };

        _sequence++;
        _orders.Insert(0, order);
        return order;
    }

    private void Seed()
    {
        var now = DateTime.Now;

        _orders.Add(new OrderSummaryDto
        {
            OrderNumber = "BDC-0988",
            CreatedAt = now.AddDays(-5),
            Status = OrderStatus.Delivered,
            LineCount = 4,
            Site = "CEN",
            PreparationPost = "Magasin Central",
            RequestedBy = "Utilisateur",
            Comment = "Urgent"
        });

        _orders.Add(new OrderSummaryDto
        {
            OrderNumber = "BDC-0989",
            CreatedAt = now.AddDays(-2),
            Status = OrderStatus.Preparing,
            LineCount = 2,
            Site = "CEN",
            PreparationPost = "Magasin Bergheim",
            RequestedBy = "Utilisateur",
            Comment = string.Empty
        });
    }
}
