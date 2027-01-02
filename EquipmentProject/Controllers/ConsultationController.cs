
using EquipmentProject.Data;
using EquipmentProject.Models;
using Microsoft.AspNetCore.Mvc;
using Telegram.Bot;
using Telegram.Bot.Types.ReplyMarkups;

namespace ArmiVit.Controllers
{
    // Публічний контролер: форму на сторінці товару відправляє будь-який відвідувач,
    // тому ТУТ НЕ ставимо захист входу (він потрібен лише адмін-контролеру ConsultationOrdersController).
    public class ConsultationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly TelegramBotClient _bot;
        private readonly IConfiguration _config;
        public ConsultationController(
     ApplicationDbContext context,
     TelegramBotClient bot,
     IConfiguration config)
        {
            _context = context;
            _bot = bot;
            _config = config;
        }

        // POST /Consultation/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int productId,
            string? customerName,
            string? phone,
            string? productUrl,
            string? website)
        {
            // Пастка для ботів: людина це приховане поле не бачить і не заповнює.
            // Боту відповідаємо «успіхом», але нічого не зберігаємо.
            if (!string.IsNullOrEmpty(website))
            {
                return Ok(new { ok = true });
            }

            customerName = customerName?.Trim() ?? "";
            phone = phone?.Trim() ?? "";

            if (customerName.Length == 0 || customerName.Length > 60)
            {
                return Fail("Вкажіть ім’я (до 60 символів).");
            }

            var digits = phone.Count(c => c is >= '0' and <= '9');
            var onlyAllowedChars = phone.All(c => (c is >= '0' and <= '9') || "+()- ".Contains(c));

            if (phone.Length > 20 || digits < 10 || digits > 15 || !onlyAllowedChars)
            {
                return Fail("Вкажіть коректний номер телефону (мінімум 10 цифр).");
            }

            // Назву беремо з бази, а не з форми. Якщо у вашому Product поля називаються інакше
            // (не Name / IsDeleted) — виправте тут.
            var product = _context.Products
                .Where(p => p.Id == productId && !p.IsDeleted)
                .Select(p => new
                {
                    p.Id,
                    p.ProductName,
                    p.Articul,
                    p.Price
                })
                .FirstOrDefault();

            if (product == null)
            {
                return Fail("Товар не знайдено.");
            }

            // Зберігаємо лише адресу з нашого ж сайту
            string? url = null;
            if (!string.IsNullOrWhiteSpace(productUrl) && productUrl.Length <= 300 && Url.IsLocalUrl(productUrl))
            {
                url = productUrl;
            }

            // Захист від подвійного натискання: те саме замовлення за останні 2 хвилини не дублюємо
            var since = DateTime.UtcNow.AddMinutes(-2);
            var duplicate = _context.ConsultationOrders.Any(o =>
                o.ProductId == product.Id && o.Phone == phone && o.CreatedAt > since);

            if (!duplicate)
            {
                _context.ConsultationOrders.Add(new ConsultationOrder
                {
                    CustomerName = customerName,
                    Phone = phone,
                    ProductId = product.Id,
                    ProductName = product.ProductName.Length > 300
                        ? product.ProductName[..300]
                        : product.ProductName,
                    ProductUrl = url,
                    CreatedAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();

                // Відправлення повідомлення в особистий Telegram
                // Відправлення повідомлення в Telegram
                // Повідомлення адміністратору про нову консультацію
                try
                {
                    var chatId = _config["Telegram:ChatId"];

                    if (!string.IsNullOrWhiteSpace(chatId))
                    {
                        var message = "🔔 У ВАС НОВА КОНСУЛЬТАЦІЯ!\n\n" +
                                      "На сайті оформлено нову заявку.";

                        var keyboard = new InlineKeyboardMarkup(new[]
  {
    new[]
    {
        InlineKeyboardButton.WithCallbackData(
            "📋 Переглянути всі консультації",
            "consultations")
    }
});
                        await _bot.SendMessage(
                            chatId: chatId,
                            text: message,
                            replyMarkup: keyboard
                        );
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Помилка відправки Telegram: " + ex.Message);
                }
            }

            return Ok(new { ok = true });

         
        }

        private IActionResult Fail(string message)
        {
            return BadRequest(new { ok = false, message });
        }
    }
}