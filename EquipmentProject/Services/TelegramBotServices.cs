
using EquipmentProject.Data;
using EquipmentProject.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace EquipmentProject.Services;

public class TelegramBotService : BackgroundService
{
    private readonly string _token;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string? _adminChatId;
    private const int PageSize = 5;

    public TelegramBotService(
        IConfiguration config,
        IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        _adminChatId = config["Telegram:ChatId"];
        _token = config["Telegram:Token"]
            ?? throw new InvalidOperationException(
                "Не вказано Telegram:Token");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var bot = new TelegramBotClient(_token);

        var mainKeyboard = new ReplyKeyboardMarkup(new[]
        {
        new KeyboardButton[] { "🛍️ Наші товари" },
        new KeyboardButton[] { "📞 Контакти" }
    })
        {
            ResizeKeyboard = true,
            IsPersistent = true
        };

        var offset = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var updates = await bot.GetUpdates(
                    offset: offset,
                    timeout: 30,
                    cancellationToken: stoppingToken
                );

                foreach (var update in updates)
                {
                    offset = update.Id + 1;

                    // Звичайні повідомлення
                    if (update.Message?.Text is string messageText)
                    {
                        var chat = update.Message.Chat;
                        var text = messageText.Trim();

                        if (text == "/start")
                        {
                            await bot.SendMessage(
                                chat.Id,
                                "Вітаємо у нашому магазині! 👋\n\nОберіть потрібний розділ:",
                                replyMarkup: mainKeyboard,
                                cancellationToken: stoppingToken
                            );
                        }
                        else if (text == "🛍️ Наші товари")
                        {
                            await ShowCategories(
                                bot, chat.Id, 0, stoppingToken
                            );
                        }
                        else if (text == "📞 Контакти")
                        {
                            await SendContacts(
                                bot, chat, stoppingToken
                            );
                        }
                    }

                    // Натискання Inline-кнопок
                    if (update.CallbackQuery is { } callback)
                    {
                        if (callback.Data == null || callback.Message == null)
                            continue;

                        await bot.AnswerCallbackQuery(
                            callback.Id,
                            cancellationToken: stoppingToken
                        );

                        var chatId = callback.Message.Chat.Id;
                        var messageId = callback.Message.MessageId;
                        var data = callback.Data.Split(':');

                        switch (data[0])
                        {
                            case "consultations":
                                {
                                    if (chatId.ToString() != _adminChatId)
                                    {
                                        await bot.SendMessage(
                                            chatId,
                                            "⛔ У вас немає доступу до консультацій.",
                                            cancellationToken: stoppingToken
                                        );

                                        break;
                                    }

                                    int page = 0;

                                    if (data.Length > 1)
                                    {
                                        int.TryParse(data[1], out page);
                                    }

                                    await ShowConsultations(
                                        bot,
                                        chatId,
                                        page,
                                        stoppingToken,
                                        messageId
                                    );

                                    break;
                                }


                            case "home":
                                await bot.EditMessageText(
                                    chatId,
                                    messageId,
                                    "🏠 Головне меню\n\nОберіть розділ за допомогою кнопок унизу чату.",
                                    cancellationToken: stoppingToken
                                );
                                break;

                            case "cat":
                                await ShowCategories(
                                    bot, chatId,
                                    int.Parse(data[1]),
                                    stoppingToken, messageId
                                );
                                break;

                            case "sub":
                                await ShowSubcategories(
                                    bot, chatId,
                                    int.Parse(data[1]),
                                    int.Parse(data[2]),
                                    int.Parse(data[3]),
                                    stoppingToken, messageId
                                );
                                break;

                            case "prod":
                                await ShowProducts(
                                    bot, chatId,
                                    int.Parse(data[1]),
                                    int.Parse(data[2]),
                                    int.Parse(data[3]),
                                    int.Parse(data[4]),
                                    int.Parse(data[5]),
                                    stoppingToken, messageId
                                );
                                break;

                            case "item":
                                await ShowProductInfo(
                                    bot, chatId,
                                    int.Parse(data[1]),
                                    int.Parse(data[2]),
                                    int.Parse(data[3]),
                                    int.Parse(data[4]),
                                    int.Parse(data[5]),
                                    int.Parse(data[6]),
                                    stoppingToken, messageId
                                );
                                break;
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Запиши помилку в журнал і продовжуй опитування.
                Console.WriteLine($"Telegram bot error: {ex.Message}");
                await Task.Delay(3000, stoppingToken);
            }
        }
    }

    // ==========================================
    // КОНСУЛЬТАЦІЇ
    // ==========================================

    private async Task ShowConsultations(
        TelegramBotClient bot,
        long chatId,
        int page,
        CancellationToken ct,
        int? messageId = null)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var totalCount = await db.ConsultationOrders.CountAsync(ct);

        var totalPages = Math.Max(
            1,
            (int)Math.Ceiling(totalCount / (double)PageSize)
        );

        page = Math.Clamp(page, 0, totalPages - 1);

        var orders = await db.ConsultationOrders
            .OrderByDescending(o => o.CreatedAt)
            .Skip(page * PageSize)
            .Take(PageSize)
            .ToListAsync(ct);

        string text = "📋 ВСІ КОНСУЛЬТАЦІЇ\n\n";

        if (orders.Count == 0)
        {
            text += "📭 Консультацій поки немає.";
        }
        else
        {
            foreach (var order in orders)
            {
                text +=
                    $"🔔 Заявка №{order.Id}\n" +
                    $"👤 Ім'я: {order.CustomerName}\n" +
                    $"📞 Телефон: {order.Phone}\n" +
                    $"🛍️ Товар: {order.ProductName ?? "Не вказано"}\n" +
                    $"📅 Дата: {order.CreatedAt:dd.MM.yyyy HH:mm}\n" +
                    $"Статус: {(order.IsProcessed ? "✅ Оброблена" : "🆕 Нова")}\n\n" +
                    "━━━━━━━━━━━━━━\n\n";
            }
        }

        text += $"\n📄 Сторінка {page + 1} з {totalPages}";
        text += $"\n📊 Усього заявок: {totalCount}";

        var rows = new List<InlineKeyboardButton[]>();

        var navigation = new List<InlineKeyboardButton>();

        if (page > 0)
        {
            navigation.Add(
                InlineKeyboardButton.WithCallbackData(
                    "⬅️ Назад",
                    $"consultations:{page - 1}"
                )
            );
        }

        if (page < totalPages - 1)
        {
            navigation.Add(
                InlineKeyboardButton.WithCallbackData(
                    "Вперед ➡️",
                    $"consultations:{page + 1}"
                )
            );
        }

        if (navigation.Count > 0)
            rows.Add(navigation.ToArray());

        rows.Add(new[]
        {
        InlineKeyboardButton.WithCallbackData(
            "🔄 Оновити",
            $"consultations:{page}"
        )
    });

        var keyboard = new InlineKeyboardMarkup(rows);

        await ShowOrEdit(
            bot,
            chatId,
            messageId,
            text,
            keyboard,
            ct
        );
    }

    // ==========================================
    // КАТЕГОРІЇ
    // ==========================================

    private async Task ShowCategories(
        TelegramBotClient bot,
        long chatId,
        int page,
        CancellationToken ct,
        int? messageId = null)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var categories = await db.Categories
            .Where(c => !c.IsDeleted)
            .OrderBy(c => c.Order)
            .ThenBy(c => c.ProductName)
            .ToListAsync(ct);

        var totalPages = Math.Max(
            1,
            (int)Math.Ceiling(categories.Count / (double)PageSize));

        page = Math.Clamp(page, 0, totalPages - 1);

        var pageItems = categories
            .Skip(page * PageSize)
            .Take(PageSize)
            .ToList();

        var rows = new List<InlineKeyboardButton[]>();

        foreach (var category in pageItems)
        {
            rows.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    $"📁 {category.ProductName}",
                    $"sub:{category.Id}:{page}:0")
            });
        }

        AddPagination(rows, "cat", page, totalPages);

        rows.Add(new[]
        {
            InlineKeyboardButton.WithCallbackData(
                "🏠 Головне меню", "home")
        });

        var keyboard = new InlineKeyboardMarkup(rows);

        var text =
            $"🛍️ КАТАЛОГ ТОВАРІВ\n\n" +
            $"Оберіть категорію:\n\n" +
            $"Сторінка {page + 1} з {totalPages}";

        await ShowOrEdit(
            bot, chatId, messageId, text, keyboard, ct);
    }

    // ==========================================
    // ПІДКАТЕГОРІЇ
    // ==========================================

    private async Task ShowSubcategories(
        TelegramBotClient bot,
        long chatId,
        int categoryId,
        int categoryPage,
        int page,
        CancellationToken ct,
        int? messageId = null)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var category = await db.Categories
            .FirstOrDefaultAsync(
                c => c.Id == categoryId && !c.IsDeleted, ct);

        if (category == null)
            return;

        var subcategories = await db.Subcategories
            .Where(s =>
                s.CategoriesId == categoryId &&
                !s.IsDeleted)
            .OrderBy(s => s.Order)
            .ThenBy(s => s.NameSubcategory)
            .ToListAsync(ct);

        var totalPages = Math.Max(
            1,
            (int)Math.Ceiling(
                subcategories.Count / (double)PageSize));

        page = Math.Clamp(page, 0, totalPages - 1);

        var pageItems = subcategories
            .Skip(page * PageSize)
            .Take(PageSize)
            .ToList();

        var rows = new List<InlineKeyboardButton[]>();

        foreach (var sub in pageItems)
        {
            rows.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    $"📂 {sub.NameSubcategory}",
                    $"prod:{sub.Id}:{categoryId}:{categoryPage}:{page}:0")
            });
        }

        AddPagination(
            rows, $"sub:{categoryId}:{categoryPage}", page, totalPages);

        rows.Add(new[]
        {
            InlineKeyboardButton.WithCallbackData(
                "⬅️ До категорій",
                $"cat:{categoryPage}")
        });

        rows.Add(new[]
        {
            InlineKeyboardButton.WithCallbackData(
                "🏠 Головне меню", "home")
        });

        var keyboard = new InlineKeyboardMarkup(rows);

        var text =
            $"📁 {category.ProductName}\n\n" +
            "Оберіть підкатегорію:\n\n" +
            $"Сторінка {page + 1} з {totalPages}";

        await ShowOrEdit(
            bot, chatId, messageId, text, keyboard, ct);
    }

    // ==========================================
    // ТОВАРИ
    // ==========================================

    private async Task ShowProducts(
        TelegramBotClient bot,
        long chatId,
        int subcategoryId,
        int categoryId,
        int categoryPage,
        int subPage,
        int page,
        CancellationToken ct,
        int? messageId = null)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var subcategory = await db.Subcategories
            .FirstOrDefaultAsync(
                s => s.Id == subcategoryId && !s.IsDeleted, ct);

        if (subcategory == null)
            return;

        var products = await db.Products
            .Where(p =>
                p.SubcategoryId == subcategoryId &&
                !p.IsDeleted &&
                p.Status == ProductStatus.InStock)
            .OrderBy(p => p.ProductName)
            .ToListAsync(ct);

        var totalPages = Math.Max(
            1,
            (int)Math.Ceiling(products.Count / (double)PageSize));

        page = Math.Clamp(page, 0, totalPages - 1);

        var pageItems = products
            .Skip(page * PageSize)
            .Take(PageSize)
            .ToList();

        var rows = new List<InlineKeyboardButton[]>();

        foreach (var product in pageItems)
        {
            rows.Add(new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    $"🛒 {product.ProductName}",
                    $"item:{product.Id}:{subcategoryId}:" +
                    $"{categoryId}:{categoryPage}:{subPage}:{page}")
            });
        }

        AddPagination(
            rows,
            $"prod:{subcategoryId}:{categoryId}:{categoryPage}:{subPage}",
            page,
            totalPages);

        rows.Add(new[]
        {
            InlineKeyboardButton.WithCallbackData(
                "⬅️ До підкатегорій",
                $"sub:{categoryId}:{categoryPage}:{subPage}")
        });

        rows.Add(new[]
        {
            InlineKeyboardButton.WithCallbackData(
                "🏠 Головне меню", "home")
        });

        var keyboard = new InlineKeyboardMarkup(rows);

        var text =
            $"📂 {subcategory.NameSubcategory}\n\n" +
            (products.Count == 0
                ? "У цій підкатегорії поки немає товарів у наявності."
                : "Оберіть товар:\n\n" +
                  $"Сторінка {page + 1} з {totalPages}");

        await ShowOrEdit(
            bot, chatId, messageId, text, keyboard, ct);
    }

    // ==========================================
    // ІНФОРМАЦІЯ ПРО ТОВАР
    // ==========================================

    private async Task ShowProductInfo(
        TelegramBotClient bot,
        long chatId,
        int productId,
        int subcategoryId,
        int categoryId,
        int categoryPage,
        int subPage,
        int productPage,
        CancellationToken ct,
        int? messageId = null)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var product = await db.Products
            .FirstOrDefaultAsync(p =>
                p.Id == productId &&
                !p.IsDeleted &&
                p.Status == ProductStatus.InStock, ct);

        if (product == null)
        {
            await ShowOrEdit(
                bot, chatId, messageId,
                "Товар більше недоступний.",
                new InlineKeyboardMarkup(new[]
                {
                    new[]
                    {
                        InlineKeyboardButton.WithCallbackData(
                            "⬅️ Назад до товарів",
                            $"prod:{subcategoryId}:{categoryId}:" +
                            $"{categoryPage}:{subPage}:{productPage}")
                    },
                    new[]
                    {
                        InlineKeyboardButton.WithCallbackData(
                            "🏠 Головне меню", "home")
                    }
                }),
                ct);

            return;
        }

        var text =
            $"🛍️ {product.ProductName}\n\n" +
            $"🔢 Артикул: {product.Articul}\n" +
            $"💰 Ціна: {product.Price} грн\n\n";

        if (!string.IsNullOrWhiteSpace(product.ShortDescription))
            text += $"📝 {product.ShortDescription}\n\n";

        if (!string.IsNullOrWhiteSpace(product.FullDescription))
            text += product.FullDescription;

        // Посилання на конкретний товар
        var productUrl =
            $"http://malma-various-works.tryasp.net/Home/ProductInfo/{product.Id}";

        var keyboard = new InlineKeyboardMarkup(new[]
        {
    // Перехід на сторінку товару
    new[]
    {
        InlineKeyboardButton.WithUrl(
            "🌐 Переглянути товар на сайті",
            productUrl)
    },

    // Назад до списку товарів
    new[]
    {
        InlineKeyboardButton.WithCallbackData(
            "⬅️ Назад до товарів",
            $"prod:{subcategoryId}:{categoryId}:" +
            $"{categoryPage}:{subPage}:{productPage}")
    },

    // Головне меню
    new[]
    {
        InlineKeyboardButton.WithCallbackData(
            "🏠 Головне меню", "home")
    }
});

        await ShowOrEdit(
            bot, chatId, messageId, text, keyboard, ct);
    }

    // ==========================================
    // КНОПКИ ПЕРЕМИКАННЯ СТОРІНОК
    // ==========================================

    private static void AddPagination(
        List<InlineKeyboardButton[]> rows,
        string prefix,
        int page,
        int totalPages)
    {
        if (totalPages <= 1)
            return;

        var buttons = new List<InlineKeyboardButton>();

        if (page > 0)
        {
            buttons.Add(
                InlineKeyboardButton.WithCallbackData(
                    "⬅️ Назад",
                    $"{prefix}:{page - 1}"));
        }

        buttons.Add(
            InlineKeyboardButton.WithCallbackData(
                $"{page + 1}/{totalPages}",
                "noop"));

        if (page < totalPages - 1)
        {
            buttons.Add(
                InlineKeyboardButton.WithCallbackData(
                    "Вперед ➡️",
                    $"{prefix}:{page + 1}"));
        }

        rows.Add(buttons.ToArray());
    }

    // ==========================================
    // НАДІСЛАННЯ АБО ОНОВЛЕННЯ ПОВІДОМЛЕННЯ
    // ==========================================

    private static async Task ShowOrEdit(
        TelegramBotClient bot,
        long chatId,
        int? messageId,
        string text,
        InlineKeyboardMarkup keyboard,
        CancellationToken ct)
    {
        if (messageId.HasValue)
        {
            await bot.EditMessageText(
                chatId,
                messageId.Value,
                text,
                replyMarkup: keyboard,
                cancellationToken: ct);
        }
        else
        {
            await bot.SendMessage(
                chatId,
                text,
                replyMarkup: keyboard,
                cancellationToken: ct);
        }
    }

    // ==========================================
    // КОНТАКТИ МАГАЗИНУ
    // ==========================================

    private async Task SendContacts(
        TelegramBotClient bot,
        Chat chat,
        CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var settings = await db.SiteSettings
            .Include(s => s.Contacts.Where(c => !c.isdeleted))
            .OrderByDescending(s => s.Id)
            .FirstOrDefaultAsync(ct);

        if (settings == null)
        {
            await bot.SendMessage(
                chat,
                "Контактну інформацію не знайдено.",
                cancellationToken: ct);

            return;
        }

        string text = "📞 КОНТАКТИ МАГАЗИНУ\n\n";

        foreach (var contact in settings.Contacts)
        {
            text += $"📍 Адреса: {contact.Address}\n";
            text += $"☎️ Телефон: {contact.PhoneNumber}\n";
            text += $"📧 Email: {contact.Email}\n";
            text += $"🕒 Графік: {contact.Schedule}\n\n";
        }

        text += "🌐 СОЦІАЛЬНІ МЕРЕЖІ\n\n";

        if (!string.IsNullOrWhiteSpace(settings.SocialYouTube))
            text += $"▶️ YouTube: {settings.SocialYouTube}\n";

        if (!string.IsNullOrWhiteSpace(settings.SocialTikTok))
            text += $"🎵 TikTok: {settings.SocialTikTok}\n";

        if (!string.IsNullOrWhiteSpace(settings.SocialFacebook))
            text += $"📘 Facebook: {settings.SocialFacebook}\n";

        if (!string.IsNullOrWhiteSpace(settings.SocialInstagram))
            text += $"📸 Instagram: {settings.SocialInstagram}\n";

        if (!string.IsNullOrWhiteSpace(settings.SocialTelegram))
            text += $"✈️ Telegram: {settings.SocialTelegram}\n";

        if (!string.IsNullOrWhiteSpace(settings.SocialWhatsApp))
            text += $"🟢 WhatsApp: {settings.SocialWhatsApp}\n";

        if (!string.IsNullOrWhiteSpace(settings.SocialViber))
            text += $"💜 Viber: {settings.SocialViber}\n";

        await bot.SendMessage(
            chat,
            text,
            cancellationToken: ct);
    }
}
