using Telegram.Bot;
using Telegram.Bot.Types;

namespace EquipmentProject.Services;

public class TelegramBotService : BackgroundService
{
    private readonly string _token;

    public TelegramBotService(IConfiguration config)
    {
        _token = config["Telegram:Token"]
            ?? throw new InvalidOperationException("Не вказано Telegram:Token");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var bot = new TelegramBotClient(_token, cancellationToken: stoppingToken);

        bot.OnMessage += async (message, type) =>
        {
            if (message.Text?.Split(' ')[0] == "/start")
            {
                await bot.SendMessage(message.Chat, "Привіт!");
            }
        };

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}