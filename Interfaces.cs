namespace lab31v1;

// ══════════════════════════════════════════════
//  ІНТЕРФЕЙСИ ЗАЛЕЖНОСТЕЙ
// ══════════════════════════════════════════════

/// <summary>
/// Репозиторій для роботи з замовленнями у сховищі даних.
/// </summary>
public interface IOrderRepository
{
    /// <summary>Повертає замовлення за ідентифікатором або null.</summary>
    Order? GetById(int id);

    /// <summary>Зберігає нове замовлення. Повертає збережений об'єкт.</summary>
    Order Save(Order order);

    /// <summary>Оновлює існуюче замовлення.</summary>
    void Update(Order order);

    /// <summary>Перевіряє, чи існує замовлення з вказаним id.</summary>
    bool Exists(int id);
}

/// <summary>
/// Сервіс відправлення електронних листів.
/// </summary>
public interface IEmailService
{
    /// <summary>Надсилає підтвердження замовлення на вказану адресу.</summary>
    void SendOrderConfirmation(string toEmail, Order order);

    /// <summary>Надсилає сповіщення про скасування замовлення.</summary>
    void SendCancellationNotice(string toEmail, Order order);
}
