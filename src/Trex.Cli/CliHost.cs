using CommandLine;
using System.Text;

namespace CyberAus.Trex.Cli;

/// <summary>
/// CLI options for the Trex application.
/// </summary>
public class CliOptions
{
    [Option("config", HelpText = "Path to the configuration file")]
    public string? ConfigPath { get; set; }

    [Option("command", HelpText = "Command to execute")]
    public string Command { get; set; } = "help";

    [Option("verbose", HelpText = "Enable verbose output")]
    public bool Verbose { get; set; }

    [Option("output", HelpText = "Output format (console, json)")]
    public string OutputFormat { get; set; } = "console";
}

/// <summary>
/// The CLI host for Trex.
/// </summary>
public class CliHost
{
    private readonly IConfigurationProvider _configurationProvider;
    private readonly IToolExecutionService _toolExecutionService;
    private readonly IAssessmentCoordinator _assessmentCoordinator;

    public CliHost(
        IConfigurationProvider configurationProvider,
        IToolExecutionService toolExecutionService,
        IAssessmentCoordinator assessmentCoordinator)
    {
        _configurationProvider = configurationProvider ?? throw new ArgumentNullException(nameof(configurationProvider));
        _toolExecutionService = toolExecutionService ?? throw new ArgumentNullException(nameof(toolExecutionService));
        _assessmentCoordinator = assessmentCoordinator ?? throw new ArgumentNullException(nameof(assessmentCoordinator));
    }

    /// <summary>
    /// Runs the CLI application.
    /// </summary>
    public async Task<int> RunAsync(string[] args)
    {
        try
        {
            var result = Parser.Default.ParseArguments<CliOptions>(args);

            if (result.Value == null)
            {
                return 1;
            }

            var options = result.Value;

            Console.WriteLine();
            Console.WriteLine($"Trex CLI v1.0.0");
            Console.WriteLine($"Command: {options.Command}");
            Console.WriteLine();

            switch (options.Command.ToLower())
            {
                case "help":
                    return await ShowHelpAsync(options);
                case "config":
                    return await ShowConfigAsync(options);
                case "status":
                    return await ShowStatusAsync(options);
                case "version":
                    return await ShowVersionAsync(options);
                default:
                    Console.WriteLine($"Unknown command: {options.Command}");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    /// <summary>
    /// Shows the help message.
    /// </summary>
    private async Task<int> ShowHelpAsync(CliOptions options)
    {
        Console.WriteLine("Trex CLI Help");
        Console.WriteLine("Usage: trex [options] <command>");
        Console.WriteLine("Commands:");
        Console.WriteLine("  help       Show this help message");
        Console.WriteLine("  config     Show configuration");
        Console.WriteLine("  status     Show system status");
        Console.WriteLine("  version    Show version information");
        Console.WriteLine("Options:");
        Console.WriteLine("  --config    Path to the configuration file");
        Console.WriteLine("  --verbose   Enable verbose output");
        Console.WriteLine("  --output    Output format (console, json)");

        return 0;
    }

    /// <summary>
    /// Shows the configuration.
    /// </summary>
    private async Task<int> ShowConfigAsync(CliOptions options)
    {
        try
        {
            var configuration = await _configurationProvider.LoadAsync();

            Console.WriteLine("Trex Configuration");
            Console.WriteLine($"Organisation: {configuration.Organisation.Name}");
            Console.WriteLine($"Business Email: {configuration.Organisation.BusinessEmail}");
            Console.WriteLine($"Website: {configuration.Organisation.Website ?? "Not set"}");
            Console.WriteLine($"Scope: {configuration.Infrastructure.Scope}");
            Console.WriteLine($"Services: {configuration.Infrastructure.Services.Count}");

            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading configuration: {ex.Message}");
            return 1;
        }
    }

    /// <summary>
    /// Shows the system status.
    /// </summary>
    private async Task<int> ShowStatusAsync(CliOptions options)
    {
        try
        {
            var progress = await _assessmentCoordinator.GetProgressAsync();

            Console.WriteLine("Trex Status");
            Console.WriteLine($"Assessment ID: {progress.AssessmentId}");
            Console.WriteLine($"Organisation: {progress.OrganisationName}");
            Console.WriteLine($"Status: {progress.Status}");
            Console.WriteLine($"Progress: {progress.Progress?.ToString("0.0") ?? "N/A"}%");
            Console.WriteLine($"Elapsed: {progress.Elapsed}");

            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting status: {ex.Message}");
            return 1;
        }
    }

    /// <summary>
    /// Shows the version information.
    /// </summary>
    private async Task<int> ShowVersionAsync(CliOptions options)
    {
        Console.WriteLine("Trex Version");
        Console.WriteLine("Version: 1.0.0");
        Console.WriteLine("Framework: .NET 10.0");
        Console.WriteLine("HDF Version: 3.9");

        return 0;
    }
}
