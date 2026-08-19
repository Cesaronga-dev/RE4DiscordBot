using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RE4DiscordBot.Bot.Commands;
using RE4DiscordBot.GameInterface;

namespace RE4DiscordBot.Bot;

public sealed class BotService : BackgroundService
{
    private readonly DiscordSocketClient _client;
    private readonly IConfiguration _config;
    private readonly ILogger<BotService> _logger;
    private readonly PlayerCommands _commands;

    public BotService(
        IConfiguration config,
        ILogger<BotService> logger,
        PlayerController player,
        KeyboardSpawner spawner,
        ILogger<PlayerCommands> cmdLogger)
    {
        _config = config;
        _logger = logger;

        _client = new DiscordSocketClient(new DiscordSocketConfig
        {
            LogLevel = LogSeverity.Info,
            GatewayIntents = GatewayIntents.Guilds
        });

        _commands = new PlayerCommands(player, spawner, cmdLogger);

        _client.Log += OnLog;
        _client.Ready += OnReady;
        _client.SlashCommandExecuted += OnSlashCommand;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var token = _config["Discord:BotToken"]
            ?? throw new InvalidOperationException(
                "Falta 'Discord:BotToken' en appsettings.json");

        await _client.LoginAsync(TokenType.Bot, token);
        await _client.StartAsync();

        _logger.LogInformation("🤖 Bot iniciado, esperando conexión a Discord...");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private Task OnReady()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                _logger.LogInformation("✅ Bot conectado como {User}",
                    _client.CurrentUser.Username);

                var guildIdStr = _config["Discord:GuildId"]
                    ?? throw new InvalidOperationException("Falta GuildId");

                var guild = _client.GetGuild(ulong.Parse(guildIdStr));

                if (guild == null)
                {
                    _logger.LogError("❌ Servidor no encontrado");
                    return;
                }

                //// Borramos TODOS los comandos existentes primero
                //_logger.LogInformation("🗑️ Borrando comandos anteriores...");
                //await guild.DeleteApplicationCommandsAsync();

                //// Registramos todos los comandos de nuevo
                //_logger.LogInformation("📝 Registrando comandos nuevos...");
                //foreach (var cmd in PlayerCommands.GetCommandDefinitions())
                //    await guild.CreateApplicationCommandAsync(cmd);



                _logger.LogInformation("✅ {Count} comandos registrados",
                    PlayerCommands.GetCommandDefinitions().Count);
            }
            catch (Exception ex)
            {
                _logger.LogError("❌ Error en OnReady: {Message}", ex.Message);
            }
        });

        return Task.CompletedTask;
    }

    private Task OnSlashCommand(SocketSlashCommand command)
    {
        _logger.LogInformation("[{User}] ejecutó /{Command}",
            command.User.Username, command.CommandName);

        _ = Task.Run(async () =>
        {
            try
            {
                await _commands.HandleAsync(command);
            }
            catch (Exception ex)
            {
                _logger.LogError("❌ Error ejecutando comando: {Message}", ex.Message);
            }
        });

        return Task.CompletedTask;
    }

    private Task OnLog(LogMessage msg)
    {
        _logger.LogInformation("{Msg}", msg.ToString());
        return Task.CompletedTask;
    }
}