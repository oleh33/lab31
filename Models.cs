namespace lab31v1;

/// <summary>Статус замовлення.</summary>
public enum OrderStatus
{
    Pending,
    Confirmed,
    Cancelled
}

/// <summary>Модель замовлення.</summary>
public class Order
{
    public int    Id         { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public string ProductName  { get; set; } = string.Empty;
    public decimal Amount      { get; set; }
    public OrderStatus Status  { get; set; } = OrderStatus.Pending;
}
