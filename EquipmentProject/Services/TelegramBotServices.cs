using EquipmentProject.Data;
using Telegram.Bot;
using Telegram.Bot.Types;
using Microsoft.Extensions.DependencyInjection;

namespace EquipmentProject.Services;

public class TelegramBotService : BackgroundService
{
    private readonly string _token;
    private readonly IServiceScopeFactory _scopeFactory;

    public TelegramBotService(
        IConfiguration config,
        IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;

        _token = config["Telegram:Token"]
            ?? throw new InvalidOperationException("Не вказано Telegram:Token");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var bot = new TelegramBotClient(_token, cancellationToken: stoppingToken); 
        using var scope = _scopeFactory.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

        bot.OnMessage += async (message, type) =>
        {
            if (message.Text?.Split(' ')[0] == "/start")
            {
                await bot.SendMessage(message.Chat, "Привіт!");
            }
            else if (message.Text?.Split(' ')[0] == "/contact")
            {
               

                var product = context.Products.Where(p => p.IsDeleted == false).ToList();
                string allproducts="";
                foreach (var item in product)
                {
                    allproducts += $"🔹 {item.ProductName}\n";
                    allproducts += $"   💰 Ціна: {item.Price} грн\n\n";

                }

                      bot.SendMessage(
                    message.Chat,allproducts
                    
                );
                
              
            }

        };

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}