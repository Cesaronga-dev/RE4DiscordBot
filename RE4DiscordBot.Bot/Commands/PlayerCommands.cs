using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using RE4DiscordBot.GameInterface;

namespace RE4DiscordBot.Bot.Commands;

public sealed class PlayerCommands
{
    private readonly PlayerController _player;
    private readonly KeyboardSpawner _spawner;
    private readonly ILogger<PlayerCommands> _logger;

    private readonly Dictionary<ulong, DateTime> _lastCommand = new();
    private readonly TimeSpan _cooldown = TimeSpan.FromSeconds(10);

    public PlayerCommands(PlayerController player, KeyboardSpawner spawner,  ILogger<PlayerCommands> logger)
    {
        _player = player;
        _spawner = spawner;
        _logger = logger;
    }

    public static IReadOnlyList<SlashCommandProperties> GetCommandDefinitions() =>
    [
        // ─── Vida ───────────────────────────────────────
        new SlashCommandBuilder()
            .WithName("vida")
            .WithDescription("Ponme vida de entre 1 a 100 porciento padrino")
            .AddOption("cantidad", ApplicationCommandOptionType.Integer,
                "Porcentaje de vida (0 a 100)", isRequired: true)
            .Build(),

        new SlashCommandBuilder()
            .WithName("curar")
            .WithDescription("Curame todo pa")
            .Build(),

        new SlashCommandBuilder()
            .WithName("danio")
            .WithDescription("Hazme un porcentaje de daño papu")
            .AddOption("cantidad", ApplicationCommandOptionType.Integer,
                "Porcentaje de daño (1 a 99)", isRequired: true)
            .Build(),

        new SlashCommandBuilder()
            .WithName("vida_actual")
            .WithDescription("Te la muestro ... la vida que tengo nene")
            .Build(),

        // ─── Modo dios ──────────────────────────────────
        new SlashCommandBuilder()
            .WithName("dios")
            .WithDescription("Activa o desactiva el modo 'dios', entre comillas porque no lo pude implemnetar tan bien")
            .AddOption("activar", ApplicationCommandOptionType.Boolean,
                "true = activar, false = desactivar", isRequired: true)
            .Build(),

        // ─── Munición ───────────────────────────────────
        new SlashCommandBuilder()
            .WithName("municion")
            .WithDescription("Da munición al arma equipada (una verga, no hace nada)")
            .AddOption("cantidad", ApplicationCommandOptionType.Integer,
                "Cantidad de balas (default 30)", isRequired: false)
            .Build(),

        // ─── Pesetas ────────────────────────────────────

        new SlashCommandBuilder()
            .WithName("pesetas_actual")
            .WithDescription("Te digo cuanto varo tengo")
            .Build(),
                
        new SlashCommandBuilder()
            .WithName("money")
            .WithDescription("Prestame plata (100,000)")
            .Build(),

        new SlashCommandBuilder()
            .WithName("imbroke")
            .WithDescription("Me asaltan weon (-100,000)")
            .Build(),

        // ─── Enemigos ───────────────────────────────────
        new SlashCommandBuilder()
            .WithName("matar_enemigos")
            .WithDescription("Dios es grande y mata a los enemigos cercanos")
            .Build(),

        new SlashCommandBuilder()
            .WithName("dañar_enemigos")
            .WithDescription("Aplica daño enemigos cercanos (la verdad no se si jale)")
            .AddOption("cantidad", ApplicationCommandOptionType.Integer,
                "Porcentaje de daño (1-99)", isRequired: false)
            .Build(),
        // ─── Spawn con teclado ──────────────────────────────
        new SlashCommandBuilder()
            .WithName("invocar")
            .WithDescription("Invoca enemigos específicos papu (máximo 5)")
            .AddOption(new SlashCommandOptionBuilder()
                .WithName("tipo")
                .WithDescription("Tipo de enemigo a invocar")
                .WithRequired(true)
                .WithType(ApplicationCommandOptionType.String)
                .AddChoice("🌽 Ganado",     "ganado")
                .AddChoice("🙏 Monje",      "monje")
                .AddChoice("🪖 Soldado",    "soldado")
                .AddChoice("💪 Bruto",      "bruto")
                .AddChoice("🦟 Novistador", "novistador")
                .AddChoice("🪚 Dr. Salvador","salvador")
                .AddChoice("🦅 Garrador",   "garrador")
                .AddChoice("🕷️ Araña",      "arana")
                .AddChoice("👹 Verdugo",    "verdugo")
                .AddChoice("🐺 Lobo",       "lobo"))
            .AddOption(new SlashCommandOptionBuilder()
                .WithName("cantidad")
                .WithDescription("Cantidad de enemigos")
                .WithRequired(true)
                .WithType(ApplicationCommandOptionType.Integer)
                .AddChoice("Algo bien", 1)
                .AddChoice("Desafiante", 2)
                .AddChoice("Mmmmmmmmm ok", 3)
                .AddChoice("Quieres matarme verdad", 4)
                .AddChoice("Creo que no tienes amigos", 5))
            .Build(),

        new SlashCommandBuilder()
            .WithName("infinito")
            .WithDescription("Activa oleada de enemigos infinitos por 15 segundos")
            .Build(),

        new SlashCommandBuilder()
            .WithName("baile_improvisado")
            .WithDescription("🕺 Atrae enemigos a mi posicion, los acelera x3, los haces mini y me activa munición infinita")
            .Build(),

        // ─── Ayuda ──────────────────────────────────────
        new SlashCommandBuilder()
            .WithName("ayuda")
            .WithDescription("Muestra todos los comandos disponibles")
            .Build(),
    ];

    public async Task HandleAsync(SocketSlashCommand command)
    {
        await command.DeferAsync();

        if (!CheckCooldown(command.User.Id))
        {
            await command.FollowupAsync("⏳ Espera un momento no sea mierda.");
            return;
        }

        // Estos comandos NO necesitan que el juego responda
        if (command.CommandName == "money")
        {
            await HandleDarPesetasRapido(command);
            return;
        }

        if (command.CommandName == "imbroke")
        {
            await HandleQuitarPesetasRapido(command);
            return;
        }
        if (command.CommandName == "ayuda")
        {
            await HandleAyuda(command);
            return;
        }

        if (command.CommandName == "baile_improvisado")
        {
            await HandleEncenderBaileImprovisado(command);
            await command.FollowupAsync($"**{command.User.Username}** Esto dura solo 1 minuto, disfruta.");
            await Task.Delay(TimeSpan.FromMinutes(1));
            await HandleApagarBaileImprovisado(command);
            return;
        }

        if (command.CommandName == "invocar")
        {
            await HandleInvocar(command);
            return;
        }

        if (command.CommandName == "infinito")
        {
            await HandleInfinito(command);
            return;
        }

        // El resto sí necesita REFramework
        if (!await _player.IsGameRunning())
        {
            await command.FollowupAsync("El juego no está corriendo o REFramework no responde.");
            return;
        }

        var task = command.CommandName switch
        {
            "vida" => HandleSetHealth(command),
            "curar" => HandleHeal(command),
            "danio" => HandleDamage(command),
            "vida_actual" => HandleGetHealth(command),
            "dios" => HandleGodMode(command),
            "municion" => HandleAmmo(command),
            "pesetas_actual" => HandleGetPesetas(command),
            "matar_enemigos" => HandleKillEnemies(command),
            "dañar_enemigos" => HandleDamageEnemies(command),
            _ => UnknownCommand(command)
        };

        await task;
    }

    // ─── Vida ──────────────────────────────────────────
    private async Task HandleSetHealth(SocketSlashCommand cmd)
    {
        var pct = Math.Clamp((long)cmd.Data.Options.First().Value, 0, 100);
        bool ok = await _player.SetHealthAsync(pct / 100f);
        await cmd.FollowupAsync(ok
            ? $"**{cmd.User.Username}** Me puso la vida a **{pct}%**, sos un capo"
            : "❌ No se pudo modificar la vida.");
    }

    private async Task HandleHeal(SocketSlashCommand cmd)
    {
        bool ok = await _player.HealFullAsync();
        await cmd.FollowupAsync(ok
            ? $"🩹 **{cmd.User.Username}** Me resucito carajo"
            : "❌ No se pudo curar a Leon.");
    }

    private async Task HandleDamage(SocketSlashCommand cmd)
    {
        var pct = Math.Clamp((long)cmd.Data.Options.First().Value, 1, 99);

        var healthStr = await _player.GetHealthAsync();
        if (healthStr.StartsWith("Error"))
        {
            await cmd.FollowupAsync("❌ No se pudo leer la vida actual.");
            return;
        }

        var parts = healthStr.Split('/');
        float current = float.Parse(parts[0]);
        float max = float.Parse(parts[1].Split(' ')[0]);
        float newHp = Math.Max(1, current - (max * pct / 100f));
        bool ok = await _player.SetHealthAsync(newHp / max);

        await cmd.FollowupAsync(ok
            ? $"💀 **{cmd.User.Username}** hizo **{pct}%** puntos de daño ... eldiavlo... Vida: **{newHp:F0}/{max:F0}**"
            : "❌ No se pudo aplicar el daño.");
    }

    private async Task HandleGetHealth(SocketSlashCommand cmd)
    {
        var health = await _player.GetHealthAsync();
        await cmd.FollowupAsync(health.StartsWith("Error")
            ? "❌ No se pudo leer la vida."
            : $"❤️ Ahora tengo **{health}** de vida");
    }

    // ─── Modo dios ─────────────────────────────────────
    private async Task HandleGodMode(SocketSlashCommand cmd)
    {
        bool enable = (bool)cmd.Data.Options.First().Value;
        bool ok = await _player.SetGodModeAsync(enable);
        await cmd.FollowupAsync(ok
            ? $"Modo dios **{(enable ? "ACTIVADO" : "DESACTIVADO")}** por **{cmd.User.Username}** Gracias padre"
            : "❌ No se pudo cambiar el modo dios.");
    }

    // ─── Munición ──────────────────────────────────────
    private async Task HandleAmmo(SocketSlashCommand cmd)
    {
        var amount = cmd.Data.Options.FirstOrDefault()?.Value is long v ? (int)v : 30;
        amount = Math.Clamp(amount, 1, 999);
        bool ok = await _player.GiveAmmoAsync(amount);
        await cmd.FollowupAsync(ok
            ? $"**{cmd.User.Username}** dio **{amount}** balas a Leon! JAJAJA COMO SI FUNCIONARA"
            : "❌ No se pudo dar munición. ¿Tiene arma equipada?");
    }

    // ─── Pesetas ───────────────────────────────────────
    private async Task HandleDarPesetasRapido(SocketSlashCommand cmd)
    {
        var (ok, mensaje) = await _spawner.DarPesetasAsync();
        await cmd.FollowupAsync(ok
            ? $"💰 **{cmd.User.Username}** Ya cago el aguilaaaaa (+100.000)"
            : $"❌ {mensaje}");
    }

    private async Task HandleQuitarPesetasRapido(SocketSlashCommand cmd)
    {
        var (ok, mensaje) = await _spawner.QuitarPesetasAsync();
        await cmd.FollowupAsync(ok
            ? $"💸 **{cmd.User.Username}** No que un Mexico sin hambre Claudia (-100,000)"
            : $"❌ {mensaje}");
    }

    private async Task HandleGetPesetas(SocketSlashCommand cmd)
    {
        var ptas = await _player.GetPesetasAsync();
        await cmd.FollowupAsync(ptas.StartsWith("Error")
            ? "❌ No se pudo leer las pesetas."
            : $"Mi app BBVA dice que tengo **{ptas}** pesetas");
    }

    // ─── Enemigos ──────────────────────────────────────
    private async Task HandleKillEnemies(SocketSlashCommand cmd)
    {
        bool ok = await _player.KillAllEnemiesAsync();
        await cmd.FollowupAsync(ok
            ? $"**{cmd.User.Username}** eliminó a todos los enemigos"
            : "❌ No se pudo eliminar enemigos.");
    }

    private async Task HandleDamageEnemies(SocketSlashCommand cmd)
    {
        var pct = cmd.Data.Options.FirstOrDefault()?.Value is long v ? (int)v : 50;
        pct = Math.Clamp(pct, 1, 99);
        bool ok = await _player.DamageAllEnemiesAsync(pct / 100f);
        await cmd.FollowupAsync(ok
            ? $"⚔️ **{cmd.User.Username}** hizo **{pct}%** golpeo a los enemigos, no se si funciono"
            : "❌ No se pudo dañar enemigos.");
    }

    // ─── Spawn con teclado ─────────────────────────────
    private async Task HandleInvocar(SocketSlashCommand cmd)
    {
        var tipo = cmd.Data.Options.First().Value.ToString()!.ToLower();
        var cantidad = cmd.Data.Options.FirstOrDefault(x => x.Name == "cantidad")?.Value is long v
            ? (int)v : 1;

        //cantidad = Math.Clamp(cantidad, 1, 5);

        var nombres = new Dictionary<string, string>
        {
            ["ganado"] = "Ganados",
            ["monje"] = "Monjes",
            ["soldado"] = "Soldados",
            ["bruto"] = "Brutos",
            ["novistador"] = "Novistadores",
            ["salvador"] = "Dr. Salvadors",
            ["garrador"] = "Garradores",
            ["arana"] = "Arañas",
            ["verdugo"] = "Verdugos",
            ["lobo"] = "Lobos",
        };

        var nombre = nombres.GetValueOrDefault(tipo, tipo);

        var (ok, mensaje) = await _spawner.SpawnAsync(tipo, cantidad);

        if (ok)
        {
            await cmd.FollowupAsync(
                $"**{cmd.User.Username}** invocó **{cantidad} {nombre}**");
        }
        else
        {
            await cmd.FollowupAsync($"❌ {mensaje}");
        }
    }
    private async Task HandleEncenderBaileImprovisado(SocketSlashCommand cmd)
    {
        var (ok, mensaje) = await _spawner.EncenderBaileImprovisadoAsync();
        await cmd.FollowupAsync(ok
            ? $"**{cmd.User.Username}** activó el **Baile Improvisado!**\n" +
              "✅ Enemigos atraídos\n" +
              "✅ Velocidad x3\n" +
              "✅ Tamaño reducido\n" +
              "✅ Munición infinita"
            : $"❌ {mensaje}");
    }
    private async Task HandleApagarBaileImprovisado(SocketSlashCommand cmd)
    {
        var (ok, mensaje) = await _spawner.ApagarBaileImprovisdoAsync();
        await cmd.FollowupAsync(ok
            ? $"Se termina el baile improvisado."
            : $"❌ {mensaje}");
    }

    private async Task HandleInfinito(SocketSlashCommand cmd)
    {
        var (ok, mensaje) = await _spawner.ToggleInfiniteAsync();
        await cmd.FollowupAsync(ok
            ? $"**{cmd.User.Username}** activó **enemigos infinitos** por 20 segundos!"
            : $"⏳ {mensaje}");
    }

    // ─── Ayuda ─────────────────────────────────────────
    private async Task HandleAyuda(SocketSlashCommand cmd)
    {
        var embed = new EmbedBuilder()
            .WithTitle("🎮 RE4 Discord Bot — Comandos disponibles")
            .WithColor(Color.Red)
            .WithDescription("Estos son todos los comandos que puedes usar para afectar la partida de Leon:")
            .AddField("❤️ Vida",
                "/vida_actual — Muestra la vida actual\n" +
                "/vida [0-100] — Establece la vida en %\n" +
                "/curar — Cura a Leon al máximo\n" +
                "/danio [1-99] — Aplica % de daño a Leon (Lo mismo que /vida alch)")
            .AddField("🛡️ Modo Dios",
                "/dios true — Activa invencibilidad\n" +
                "/dios false — Desactiva invencibilidad")
            .AddField("🔫 Munición",
                "/municion [cantidad] — Da balas al arma equipada (default 30) NO CHARCHA")
            .AddField("💰 Pesetas",
                "/pesetas_actual — Muestra las pesetas actuales\n" +
                "/money — Da 100,000 pesetas a Leon\n" +
                "/imbroke - Quita 100,000 pesetas a Leon." )
            .AddField("👹 Enemigos",
                "/matar_enemigos — Elimina todos los enemigos\n")
            .AddField("👹 Invocar Enemigos",
                "/invocar [tipo] [1-5] — Invoca enemigos específicos\n" +
                "Tipos: ganado, monje, soldado, bruto, novistador, salvador, garrador, araña, verdugo (máx 2 verdugos cada/2min), lobo\n" +
                "/infinito — Oleada infinita por 20s segundos")
            .AddField("🕺 Eventos",
                "/baile_improvisado — Atrae enemigos, acelera x3, los hace mini y me da munición infinita solo por un minutillo\n")
            .WithFooter("⏳ Cooldown de 10 segundos entre comandos por usuario")
            .Build();

        await cmd.FollowupAsync(embed: embed);
    }

    private async Task UnknownCommand(SocketSlashCommand cmd)
        => await cmd.FollowupAsync("❓ Comando desconocido.");
    
    // ─── Rate limiting ──────────────────────────────────
    private bool CheckCooldown(ulong userId)
    {
        if (_lastCommand.TryGetValue(userId, out var last) &&
            DateTime.UtcNow - last < _cooldown)
            return false;

        _lastCommand[userId] = DateTime.UtcNow;
        return true;
    }
}