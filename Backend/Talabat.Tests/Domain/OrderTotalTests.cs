using Talabat.Domain.Entities.OrderAggregate;

namespace Talabat.Tests.Domain;

public class OrderTotalTests
{
    [Fact]
    public void GetTotal_AddsDeliveryCostToSubtotal()
    {
        var order = new Order
        {
            Subtotal = 100m,
            DeliveryMethod = new DeliveryMethod("Standard", "2 days", 15m, "2 days")
        };

        Assert.Equal(115m, order.GetTotal());
    }

    [Fact]
    public void GetTotal_WithoutDeliveryMethod_ReturnsSubtotal()
    {
        var order = new Order { Subtotal = 100m, DeliveryMethod = null };

        Assert.Equal(100m, order.GetTotal());
    }

    [Fact]
    public void NewOrder_DefaultsToPendingStatus()
    {
        Assert.Equal(OrderStatus.Pending, new Order().OrderStatus);
    }
}
