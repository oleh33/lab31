using lab31v1;
using Moq;
using Xunit;

namespace lab31v1.Tests;

/// <summary>
/// Юніт-тести для <see cref="OrderService"/>.
/// Залежності <see cref="IOrderRepository"/> та <see cref="IEmailService"/>
/// замінено mock-об'єктами за допомогою Moq.
/// </summary>
public class OrderServiceTests
{
    // ── Спільні mock-об'єкти та SUT (System Under Test) ──────────────
    private readonly Mock<IOrderRepository> _repoMock;
    private readonly Mock<IEmailService>    _emailMock;
    private readonly OrderService           _service;

    public OrderServiceTests()
    {
        _repoMock  = new Mock<IOrderRepository>();
        _emailMock = new Mock<IEmailService>();
        _service   = new OrderService(_repoMock.Object, _emailMock.Object);
    }

    // ══════════════════════════════════════════════════════════════════
    //  PlaceOrder — успішні сценарії
    // ══════════════════════════════════════════════════════════════════

    [Fact]
    public void PlaceOrder_ValidData_ReturnsSavedOrder()
    {
        // Arrange
        var savedOrder = new Order { Id = 1, CustomerEmail = "user@test.com",
                                     ProductName = "Laptop", Amount = 999m,
                                     Status = OrderStatus.Confirmed };

        _repoMock.Setup(r => r.Save(It.IsAny<Order>()))
                 .Returns(savedOrder);

        // Act
        var result = _service.PlaceOrder("user@test.com", "Laptop", 999m);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.Id);
        Assert.Equal(OrderStatus.Confirmed, result.Status);
    }

    [Fact]
    public void PlaceOrder_ValidData_CallsSaveOnRepository()
    {
        // Arrange
        _repoMock.Setup(r => r.Save(It.IsAny<Order>()))
                 .Returns((Order o) => o);

        // Act
        _service.PlaceOrder("user@test.com", "Phone", 500m);

        // Verify — репозиторій Save() має бути викликаний рівно 1 раз
        _repoMock.Verify(r => r.Save(It.IsAny<Order>()), Times.Once);
    }

    [Fact]
    public void PlaceOrder_ValidData_SendsConfirmationEmail()
    {
        // Arrange
        var savedOrder = new Order { Id = 2, CustomerEmail = "client@mail.com",
                                     ProductName = "Tablet", Amount = 350m };
        _repoMock.Setup(r => r.Save(It.IsAny<Order>())).Returns(savedOrder);

        // Act
        _service.PlaceOrder("client@mail.com", "Tablet", 350m);

        // Verify — email відправлено на правильну адресу
        _emailMock.Verify(
            e => e.SendOrderConfirmation("client@mail.com", savedOrder),
            Times.Once);
    }

    [Fact]
    public void PlaceOrder_ValidData_OrderStatusIsConfirmed()
    {
        // Arrange
        _repoMock.Setup(r => r.Save(It.IsAny<Order>()))
                 .Returns((Order o) => { o.Id = 5; return o; });

        // Act
        var result = _service.PlaceOrder("a@b.com", "Book", 50m);

        // Assert
        Assert.Equal(OrderStatus.Confirmed, result.Status);
    }

    // ══════════════════════════════════════════════════════════════════
    //  PlaceOrder — валідація (виняткові ситуації)
    // ══════════════════════════════════════════════════════════════════

    [Theory]
    [InlineData("",    "Product", 100)]
    [InlineData("   ", "Product", 100)]
    public void PlaceOrder_EmptyEmail_ThrowsArgumentException(
        string email, string product, decimal amount)
    {
        Assert.Throws<ArgumentException>(
            () => _service.PlaceOrder(email, product, amount));
    }

    [Fact]
    public void PlaceOrder_EmptyProductName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => _service.PlaceOrder("ok@mail.com", "", 100m));
    }

    [Theory]
    [InlineData(  0)]
    [InlineData( -1)]
    [InlineData(-100)]
    public void PlaceOrder_NonPositiveAmount_ThrowsArgumentOutOfRangeException(
        decimal amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _service.PlaceOrder("ok@mail.com", "Widget", amount));
    }

    [Fact]
    public void PlaceOrder_InvalidData_DoesNotCallRepository()
    {
        // При невалідних даних репозиторій НЕ має викликатись
        try { _service.PlaceOrder("", "X", 10m); } catch { /* очікуємо виняток */ }

        _repoMock.Verify(r => r.Save(It.IsAny<Order>()), Times.Never);
    }

    // ══════════════════════════════════════════════════════════════════
    //  CancelOrder — успішні сценарії
    // ══════════════════════════════════════════════════════════════════

    [Fact]
    public void CancelOrder_ExistingOrder_UpdatesStatusAndSendsEmail()
    {
        // Arrange
        var order = new Order { Id = 10, CustomerEmail = "vip@mail.com",
                                ProductName = "TV", Amount = 1500m,
                                Status = OrderStatus.Confirmed };

        _repoMock.Setup(r => r.GetById(10)).Returns(order);

        // Act
        _service.CancelOrder(10);

        // Assert: статус змінився
        Assert.Equal(OrderStatus.Cancelled, order.Status);

        // Verify: репозиторій оновлено
        _repoMock.Verify(r => r.Update(order), Times.Once);

        // Verify: email скасування відправлено
        _emailMock.Verify(
            e => e.SendCancellationNotice("vip@mail.com", order),
            Times.Once);
    }

    [Fact]
    public void CancelOrder_NonExistingOrder_ThrowsInvalidOperationException()
    {
        // Arrange: репозиторій повертає null
        _repoMock.Setup(r => r.GetById(99)).Returns((Order?)null);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(
            () => _service.CancelOrder(99));

        Assert.Contains("99", ex.Message);
    }

    [Fact]
    public void CancelOrder_AlreadyCancelledOrder_ThrowsInvalidOperationException()
    {
        // Arrange
        var order = new Order { Id = 7, Status = OrderStatus.Cancelled,
                                CustomerEmail = "x@x.com", ProductName = "X", Amount = 1m };
        _repoMock.Setup(r => r.GetById(7)).Returns(order);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => _service.CancelOrder(7));

        // Verify: email НЕ відправлявся при повторному скасуванні
        _emailMock.Verify(
            e => e.SendCancellationNotice(It.IsAny<string>(), It.IsAny<Order>()),
            Times.Never);
    }

    // ══════════════════════════════════════════════════════════════════
    //  GetOrder
    // ══════════════════════════════════════════════════════════════════

    [Fact]
    public void GetOrder_ExistingId_ReturnsOrder()
    {
        // Arrange
        var order = new Order { Id = 3, ProductName = "Mouse", Amount = 30m };
        _repoMock.Setup(r => r.GetById(3)).Returns(order);

        // Act
        var result = _service.GetOrder(3);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(3, result.Id);
        _repoMock.Verify(r => r.GetById(3), Times.Once);
    }

    [Fact]
    public void GetOrder_NonExistingId_ReturnsNull()
    {
        _repoMock.Setup(r => r.GetById(It.IsAny<int>())).Returns((Order?)null);

        var result = _service.GetOrder(999);

        Assert.Null(result);
    }
}
