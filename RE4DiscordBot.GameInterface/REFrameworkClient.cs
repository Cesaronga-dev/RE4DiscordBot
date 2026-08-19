using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace RE4DiscordBot.GameInterface;

public sealed class REFrameworkClient : IDisposable
{
    private readonly ILogger<REFrameworkClient> _logger;
    private readonly string _commandFile;
    private readonly string _resultFile;
    private readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    public REFrameworkClient(IConfiguration config, ILogger<REFrameworkClient> logger)
    {
        _logger = logger;

        var dataFolder = config["REFramework:GameFolder"]
            ?? @"C:\Program Files (x86)\Steam\steamapps\common\RESIDENT EVIL 4  BIOHAZARD RE4\reframework\data";

        _commandFile = Path.Combine(dataFolder, "re4bot_command.json");
        _resultFile = Path.Combine(dataFolder, "re4bot_result.json");

        _logger.LogInformation("📁 Carpeta de comunicación: {Folder}", dataFolder);
    }

    public async Task<REFrameworkResult> ExecuteLuaAsync(string luaScript)
    {
        try
        {
            if (File.Exists(_resultFile))
                File.Delete(_resultFile);

            // Escribimos el script directamente SIN JSON para evitar problemas de escape
            // Formato: primera línea es el tipo, resto es el script
            await File.WriteAllTextAsync(_commandFile, "SCRIPT\n" + luaScript);

            var deadline = DateTime.UtcNow + _timeout;
            while (DateTime.UtcNow < deadline)
            {
                await Task.Delay(100);

                if (!File.Exists(_resultFile))
                    continue;

                await Task.Delay(50);
                var json = await File.ReadAllTextAsync(_resultFile);
                File.Delete(_resultFile);

                var result = JsonSerializer.Deserialize<REFrameworkResponse>(json);
                return result?.Success == true
                    ? REFrameworkResult.Ok(result.ReturnValue)
                    : REFrameworkResult.Failure(result?.Error ?? "Error desconocido");
            }

            if (File.Exists(_commandFile)) File.Delete(_commandFile);
            return REFrameworkResult.Failure("Timeout — el juego no respondió.");
        }
        catch (Exception ex)
        {
            _logger.LogError("Error: {Message}", ex.Message);
            return REFrameworkResult.Failure($"Error: {ex.Message}");
        }
    }

    public async Task<bool> PingAsync()
    {
        try
        {
            _logger.LogInformation("🔍 Verificando carpeta: {Folder}",
                Path.GetDirectoryName(_commandFile));

            var folder = Path.GetDirectoryName(_commandFile)!;
            if (!Directory.Exists(folder))
            {
                _logger.LogError("❌ La carpeta NO existe: {Folder}", folder);
                return false;
            }
            _logger.LogInformation("✅ Carpeta existe");

            if (File.Exists(_resultFile)) File.Delete(_resultFile);

            await File.WriteAllTextAsync(_commandFile, "PING");
            _logger.LogInformation("✅ Archivo de ping escrito");

            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(3);
            while (DateTime.UtcNow < deadline)
            {
                await Task.Delay(100);
                if (!File.Exists(_resultFile)) continue;

                await Task.Delay(50);
                var json = await File.ReadAllTextAsync(_resultFile);
                File.Delete(_resultFile);
                _logger.LogInformation("✅ Respuesta recibida: {Json}", json);

                var result = JsonSerializer.Deserialize<REFrameworkResponse>(json);
                return result?.Success == true;
            }

            _logger.LogWarning("⏰ Timeout esperando respuesta del juego");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError("❌ Error en PingAsync: {Message}", ex.Message);
            return false;
        }
    }

    public void Dispose() { }
}

public record REFrameworkResult(bool Success, string? Value, string? Error)
{
    public static REFrameworkResult Ok(string? value = null) => new(true, value, null);
    public static REFrameworkResult Failure(string error) => new(false, null, error);
}

internal record REFrameworkResponse(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("returnValue")] string? ReturnValue,
    [property: JsonPropertyName("error")] string? Error
);