using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Spectre.Console;
using CyberAus.Trex;
using CyberAus.Trex.Cli;
using CyberAus.Trex.Services;

namespace CyberAus.Trex.Cli;

/// <summary>
/// Program entry point for the Trex CLI.
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        var services = new ServiceCollection();

        // Register configuration provider
        var configPath = args.FirstOrDefault(a => a.StartsWith("--config="))?.Split('=')[1]
            ?? Path.Combine(Directory.GetCurrentDirectory(), "trex.config.json");

        var configProvider = new FileConfigurationProvider(configPath);
        services.AddSingleton<IConfigurationProvider>(configProvider);

        // Register tool execution service
        var toolExecutionService = new FileToolExecutionService();
        services.AddSingleton<IToolExecutionService>(toolExecutionService);

        // Register assessment coordinator
        var assessmentCoordinator = new FileAssessmentCoordinator(configProvider);
        services.AddSingleton<IAssessmentCoordinator>(assessmentCoordinator);

        // Register CLI host
        services.AddSingleton<CliHost>();

        var provider = services.BuildServiceProvider();
        var cliHost = provider.GetRequiredService<CliHost>();

        return await cliHost.RunAsync(args);
    }
}
