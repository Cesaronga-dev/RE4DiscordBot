namespace RE4DiscordBot.Core;

public interface IGameController
{
    Task<bool> IsGameRunning();
    Task<string> GetHealthAsync();
    Task<bool> SetHealthAsync(float normalized);
    Task<bool> HealFullAsync();
    Task<bool> GiveItemAsync(int itemId, int count = 1);
    Task<bool> GiveAmmoAsync(int amount = 30);
    Task<bool> GivePesetasAsync(int amount);
    Task<bool> KillAllEnemiesAsync();
    Task<bool> DamageAllEnemiesAsync(float percent = 0.5f);
    Task<bool> SetGodModeAsync(bool enabled);
}