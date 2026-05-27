namespace lab31v1;

/// <summary>
/// Сервіс керування замовленнями.
/// Залежності передаються через конструктор (Dependency Injection).
/// </summary>
public class OrderService
{
    private readonly IOrderRepository _repository;
    private readonly IEmailService    _emailService;

    public OrderService(IOrderRepository repository, IEmailService emailService)
    {
        _repository   = repository;
        _emailService = emailService;
    }

    /// <summary>
    /// Створює нове замовлення, зберігає його і надсилає підтвердження на email.
    /// </summary>
    /// <exception cref="ArgumentException">Якщо email або назва продукту порожні.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Якщо сума ≤ 0.</exception>
    public Order PlaceOrder(string customerEmail, string productName, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(customerEmail))
            throw new ArgumentException("Email не може бути порожнім.", nameof(customerEmail));

        if (string.IsNullOrWhiteSpace(productName))
            throw new ArgumentException("Назва продукту не може бути порожньою.", nameof(productName));

        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Сума має бути більше нуля.");

        var order = new Order
        {
            CustomerEmail = customerEmail,
            ProductName   = productName,
            Amount        = amount,
            Status        = OrderStatus.Confirmed
        };

        var saved = _repository.Save(order);
        _emailService.SendOrderConfirmation(customerEmail, saved);

        return saved;
    }

    /// <summary>
    /// Скасовує замовлення за id.
    /// </summary>
    /// <exception cref="InvalidOperationException">Якщо замовлення не знайдено.</exception>
    public void CancelOrder(int orderId)
    {
        var order = _repository.GetById(orderId)
            ?? throw new InvalidOperationException($"Замовлення #{orderId} не знайдено.");

        if (order.Status == OrderStatus.Cancelled)
            throw new InvalidOperationException($"Замовлення #{orderId} вже скасовано.");

        order.Status = OrderStatus.Cancelled;
        _repository.Update(order);
        _emailService.SendCancellationNotice(order.CustomerEmail, order);
    }

    /// <summary>
    /// Повертає замовлення за id або null, якщо не знайдено.
    /// </summary>
    public Order? GetOrder(int orderId) => _repository.GetById(orderId);
}
