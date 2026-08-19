using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using RE4DiscordBot.Bot;
using RE4DiscordBot.Bot.Commands;
using RE4DiscordBot.GameInterface;

// Capturamos excepciones no manejadas
AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
{
    Console.WriteLine("=== EXCEPCION NO MANEJADA ===");
    Console.WriteLine(e.ExceptionObject.ToString());
    Console.ReadKey();
};

try
{
    var host = Host.CreateDefaultBuilder(args)
        .ConfigureServices((context, services) =>
        {
            services.AddSingleton<REFrameworkClient>();
            services.AddSingleton<PlayerController>();
            services.AddSingleton<KeyboardSpawner>();
            services.AddHostedService<BotService>();
        })
        .Build();

    await host.RunAsync();
}
catch (Exception ex)
{
    Console.WriteLine("=== ERROR AL INICIAR ===");
    Console.WriteLine(ex.ToString());
    Console.ReadKey();
}