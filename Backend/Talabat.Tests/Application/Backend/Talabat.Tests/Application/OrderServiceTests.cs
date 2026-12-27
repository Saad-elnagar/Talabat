using Moq;
using Talabat.Application.Services;
using Talabat.Domain.Entities;
using Talabat.Domain.Entities.OrderAggregate;
using Talabat.Domain.Repositories;
using Talabat.Domain.Specifications;

namespace Talabat.Tests.Application;

public class OrderServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IBasketRepository> _basketRepository = new();
    private readonly Mock<IGenericRepository<Product>> _products = new();
    private readonly Mock<IGenericRepository<DeliveryMethod>> _deliveryMethods = new();
    private readonly Mock<IGenericRepository<Order>> _orders = new();

    public OrderServiceTests()
    {
        _unitOfWork.Setup(u => u.Repository<Product>()).Returns(_products.Object);
        _unitOfWork.Setup(u => u.Repository<DeliveryMethod>()).Returns(_deliveryMethods.Object);
        _unitOfWork.Setup(u => u.Repository<Order>()).Returns(_orders.Object);
        _unitOfWork.Setup(u => u.CompleteAsync()).ReturnsAsync(1);
    }

    private OrderService CreateService() => new(_unitOfWork.Object, _basketRepository.Object);

    private static Address ShippingAddress() =>
        new("Saad", "Elnagar", "1 Test Street", "Cairo", "Cairo");

    private static Product Product(int id, decimal price, string name = "Product") =>
        new() { Id = id, Name = name, Price = price, ProductBrandId = 1, ProductTypeId = 1 };

    private static CustomerBasket Basket(params (int Id, int Quantity)[] items) =>
        new()
        {
            Id = "basket-1",
            Items = items
                .Select(i => new BasketIteam { Id = i.Id, Quantity = i.Quantity, Price = 0m })
                .ToList()
        };

    [Fact]
    public async Task CreateOrderAsync_MissingBasket_ThrowsInvalidOperation()
    {
        _basketRepository.Setup(b => b.GetBasketAsync("missing")).ReturnsAsync((CustomerBasket?)null);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().CreateOrderAsync("buyer@example.com", 1, "missing", ShippingAddress()));

        Assert.Equal("Basket is empty.", exception.Message);
    }

    [Fact]
    public async Task CreateOrderAsync_EmptyBasket_ThrowsInvalidOperation()
    {
        _basketRepository.Setup(b => b.GetBasketAsync("basket-1")).ReturnsAsync(Basket());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().CreateOrderAsync("buyer@example.com", 1, "basket-1", ShippingAddress()));
    }

    [Fact]
    public async Task CreateOrderAsync_NoProductsMatchTheBasket_ThrowsInvalidOperation()
    {
        _basketRepository.Setup(b => b.GetBasketAsync("basket-1")).ReturnsAsync(Basket((99, 1)));
        _products.Setup(p => p.ListAsync(It.IsAny<ISpecification<Product>>()))
                 .ReturnsAsync(Array.Empty<Product>());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().CreateOrderAsync("buyer@example.com", 1, "basket-1", ShippingAddress()));

        Assert.Equal("No valid products found.", exception.Message);
        _orders.Verify(o => o.AddAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task CreateOrderAsync_ValidBasket_BuildsOrderWithServerSidePrices()
    {
        _basketRepository.Setup(b => b.GetBasketAsync("basket-1")).ReturnsAsync(Basket((1, 2), (2, 1)));
        _products.Setup(p => p.ListAsync(It.IsAny<ISpecification<Product>>()))
                 .ReturnsAsync(new[] { Product(1, 10m, "Pepsi"), Product(2, 25.5m, "Chips") });
        _deliveryMethods.Setup(d => d.GetByIdAsync(3))
                        .ReturnsAsync(new DeliveryMethod("Standard", "2 days", 15m, "2 days"));

        var order = await CreateService().CreateOrderAsync("buyer@example.com", 3, "basket-1", ShippingAddress());

        Assert.Equal(2, order.Items.Count);
        Assert.Equal(45.5m, order.Subtotal);
        Assert.Equal(60.5m, order.GetTotal());
        Assert.Equal("buyer@example.com", order.BuyerEmail);
        Assert.All(order.Items, item => Assert.NotEqual(0m, item.Price));
        _orders.Verify(o => o.AddAsync(It.Is<Order>(x => x.Subtotal == 45.5m)), Times.Once);
        _unitOfWork.Verify(u => u.CompleteAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateOrderAsync_BasketItemWithoutProduct_IsSkipped()
    {
        _basketRepository.Setup(b => b.GetBasketAsync("basket-1")).ReturnsAsync(Basket((1, 1), (99, 5)));
        _products.Setup(p => p.ListAsync(It.IsAny<ISpecification<Product>>()))
                 .ReturnsAsync(new[] { Product(1, 10m) });
        _deliveryMethods.Setup(d => d.GetByIdAsync(1))
                        .ReturnsAsync(new DeliveryMethod("Standard", "2 days", 15m, "2 days"));

        var order = await CreateService().CreateOrderAsync("buyer@example.com", 1, "basket-1", ShippingAddress());

        Assert.Single(order.Items);
        Assert.Equal(10m, order.Subtotal);
    }

    [Fact]
    public async Task CreateOrderAsync_UnknownDeliveryMethod_Throws()
    {
        _basketRepository.Setup(b => b.GetBasketAsync("basket-1")).ReturnsAsync(Basket((1, 1)));
        _products.Setup(p => p.ListAsync(It.IsAny<ISpecification<Product>>()))
                 .ReturnsAsync(new[] { Product(1, 10m) });

        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateService().CreateOrderAsync("buyer@example.com", 404, "basket-1", ShippingAddress()));

        _orders.Verify(o => o.AddAsync(It.IsAny<Order>()), Times.Never);
    }
}
