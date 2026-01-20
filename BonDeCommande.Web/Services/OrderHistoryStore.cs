using BonDeCommande.Shared.Models;

namespace BonDeCommande.Web.Services;

public sealed class OrderHistoryStore
{
    private readonly List<OrderSummaryDto> _orders = new();
    private int _sequence = 1000;

    public OrderHistoryStore()
    {
    }

    public IReadOnlyList<OrderSummaryDto> Orders => _orders;

    public void SetOrders(IEnumerable<OrderSummaryDto> orders)
    {
        _orders.Clear();
        _orders.AddRange(orders);
    }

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
}
