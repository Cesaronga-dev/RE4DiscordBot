using Microsoft.Extensions.Logging;
using RE4DiscordBot.Core;

namespace RE4DiscordBot.GameInterface;

public sealed class PlayerController : IGameController
{
    private readonly REFrameworkClient _ref;
    private readonly ILogger<PlayerController> _logger;

    public PlayerController(REFrameworkClient refClient, ILogger<PlayerController> logger)
    {
        _ref = refClient;
        _logger = logger;
    }

    public async Task<bool> IsGameRunning() => await _ref.PingAsync();

    // ─── Vida ──────────────────────────────────────────────
    public async Task<string> GetHealthAsync()
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.GetHealth());
        if (!result.Success || result.Value!.StartsWith("ERROR"))
        {
            _logger.LogError("GetHealth falló: {Error}", result.Error ?? result.Value);
            return "Error al leer vida";
        }
        return result.Value!;
    }

    public async Task<bool> SetHealthAsync(float normalized)
    {
        normalized = Math.Clamp(normalized, 0f, 1f);
        var result = await _ref.ExecuteLuaAsync(LuaScripts.SetHealth(normalized));
        LogResult("SetHealth", result);
        return result.Success && result.Value!.StartsWith("OK");
    }

    public async Task<bool> HealFullAsync()
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.HealFull());
        LogResult("HealFull", result);
        return result.Success && result.Value!.StartsWith("OK");
    }

    // ─── Pesetas ───────────────────────────────────────────
    public async Task<string> GetPesetasAsync()
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.GetPesetas());
        if (!result.Success || result.Value!.StartsWith("ERROR"))
            return "Error al leer pesetas";
        return result.Value!;
    }

    public async Task<bool> GivePesetasAsync(int amount)
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.GivePesetas(amount));
        LogResult("GivePesetas", result);
        return result.Success && result.Value!.StartsWith("OK");
    }

    public async Task<bool> RemovePesetasAsync(int amount)
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.RemovePesetas(amount));
        LogResult("RemovePesetas", result);
        return result.Success && result.Value!.StartsWith("OK");
    }

    // ─── Inventario ────────────────────────────────────────
    public async Task<bool> GiveItemAsync(int itemId, int count = 1)
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.GiveItem(itemId, count));
        LogResult("GiveItem", result);
        return result.Success && result.Value == "OK";
    }

    public async Task<bool> GiveAmmoAsync(int amount = 30)
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.GiveAmmoForEquipped(amount));
        LogResult("GiveAmmo", result);
        return result.Success && result.Value!.StartsWith("OK");
    }

    // ─── Enemigos ──────────────────────────────────────────
    public async Task<bool> KillAllEnemiesAsync()
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.KillAllEnemies());
        LogResult("KillAllEnemies", result);
        return result.Success && result.Value!.StartsWith("OK");
    }

    public async Task<bool> DamageAllEnemiesAsync(float percent = 0.5f)
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.DamageAllEnemies(percent));
        LogResult("DamageAllEnemies", result);
        return result.Success && result.Value!.StartsWith("OK");
    }

    // ─── Modo dios ─────────────────────────────────────────
    public async Task<bool> SetGodModeAsync(bool enabled)
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.SetGodMode(enabled));
        LogResult("SetGodMode", result);
        return result.Success && result.Value == "OK";
    }

    // ─── Spawn ─────────────────────────────────────────────
    public async Task<bool> SpawnEnemiesAsync(int cantidad = 1)
    {
        cantidad = Math.Clamp(cantidad, 1, 3);
        var result = await _ref.ExecuteLuaAsync(LuaScripts.SpawnEnemies(cantidad));
        LogResult("SpawnEnemies", result);
        return result.Success && result.Value!.StartsWith("OK");
    }

    // ─── Baile Improvisado ─────────────────────────────────
    public async Task<bool> BaileImprovisadoAsync()
    {
        var result = await _ref.ExecuteLuaAsync(LuaScripts.BaileImprovisado());
        LogResult("BaileImprovisado", result);
        return result.Success && result.Value!.StartsWith("OK");
    }

    // ─── Helper ────────────────────────────────────────────
    private void LogResult(string action, REFrameworkResult result)
    {
        if (result.Success && !result.Value!.StartsWith("ERROR"))
            _logger.LogInformation("✅ {Action} → {Value}", action, result.Value);
        else
            _logger.LogWarning("❌ {Action} falló → {Error}",
                action, result.Error ?? result.Value);
    }
}