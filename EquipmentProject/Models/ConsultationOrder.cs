using System.ComponentModel.DataAnnotations;

namespace EquipmentProject.Models
{
    /// <summary>Замовлення консультації: покупець залишає ім’я та телефон на сторінці товару.</summary>
    public class ConsultationOrder
    {
        public int Id { get; set; }

        [Required, MaxLength(60)]
        public string CustomerName { get; set; } = string.Empty;

        [Required, MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        // Товар, зі сторінки якого прийшло замовлення. Зв’язку (FK) з Product немає навмисно:
        // замовлення лишається в базі, навіть якщо товар змінять чи видалять.
        public int? ProductId { get; set; }

        // Назва товару на момент замовлення
        [MaxLength(300)]
        public string? ProductName { get; set; }

        // Адреса сторінки товару (наприклад /Home/Product/5), щоб з адмінки відкрити її одним кліком
        [MaxLength(300)]
        public string? ProductUrl { get; set; }

        // Час у UTC
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Менеджер уже передзвонив
        public bool IsProcessed { get; set; }
    }
}