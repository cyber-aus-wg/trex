using System.Security.Claims;
using System.Text.Json;
using CommandLine;
using CyberAus.Trex.Assessment;
using CyberAus.Trex.Services;
using CyberAus.Trex.Toolchain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Spectre.Console;

namespace CyberAus.Trex.Cli;

public static class ExitCode
{
    public const int Success = 0, Failure = 1, Usage = 2, Unavailable = 3, Denied = 4, Cancelled = 130;
}

public sealed class CliOptions
{
    [Value(0, MetaName = "command")]
    public string? Command { get; set; }

    [Value(1, MetaName = "action")]
    public string? Action { get; set; }

    [Option("config")]
    public string? ConfigPath { get; set; }

    [Option("from")]
    public string? From { get; set; }

    [Option("run")]
    public string? RunId { get; set; }

    [Option("output", Default = "text")]
    public string Output { get; set; } = "text";

    [Option("acknowledge-authorisation")]
    public bool AcknowledgeAuthorisation { get; set; }

    [Option("verbose")]
    public bool Verbose { get; set; }
}

public sealed class TrexOptions
{
    public string ConfigPath { get; set; } = string.Empty;
}

/// <summary>Composes the host and maps commands to the shared services. No domain behaviour lives here.</summary>
public static class CliApplication
{
    private const string Usage = """
        Usage: trex <command> [options]
          config save --from <file>   Validate and save a configuration
          config show                 Show the saved configuration
          config validate [--from f]  Check a file, or the saved configuration
          config delete               Delete the saved configuration
          toolchain verify            Check the tools
          toolchain self-test         Run the packaged toolchain acceptance check
          assess run --acknowledge-authorisation
          assess status --run <id>    Show a run's current state
          assess cancel --run <id>    Cancel a running assessment
          version | help
        Options:
          --config <path>    Store (default: $TREX_CONFIG, else ./trex.config.json)
          --output text|json
          --verbose
        Exit codes: 0 success, 1 failure, 2 usage, 3 unavailable, 4 denied, 130 cancelled
        """;

    private static readonly HashSet<(string, string?)> Commands = new()
    {
        ("config", "save"), ("config", "show"), ("config", "validate"), ("config", "delete"),
        ("toolchain", "verify"), ("toolchain", "self-test"), ("assess", "run"),
        ("assess", "status"), ("assess", "cancel"),
    };

    public static async Task<int> RunAsync(
        string[] args, TextWriter output, TextWriter error,
        Action<IServiceCollection>? configure = null, CancellationToken cancellationToken = default)
    {
        using var parser = new Parser(settings => settings.HelpWriter = null);
        var parsed = parser.ParseArguments<CliOptions>(args);
        if (parsed is not Parsed<CliOptions> { Value: var options })
        {
            var help = parsed.Errors.Any(e => e.Tag == ErrorType.HelpRequestedError);
            (help ? output : error).WriteLine(Usage);
            return help ? ExitCode.Success : ExitCode.Usage;
        }

        switch (options.Command)
        {
            case null or "help":
                output.WriteLine(Usage);
                return ExitCode.Success;
            case "version":
                output.WriteLine($"trex {typeof(CliApplication).Assembly.GetName().Version?.ToString(3)} (HDF 3.9.0)");
                return ExitCode.Success;
        }

        if (!Commands.Contains((options.Command, options.Action))
            || options.Output is not ("text" or "json")
            || (options is { Command: "config", Action: "save" } && options.From is null))
        {
            error.WriteLine("error: unsupported or incomplete command.");
            error.WriteLine(Usage);
            return ExitCode.Usage;
        }

        try
        {
            using var host = Build(options, configure);
            return await new Commandline(host.Services, options, output, error).RunAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            error.WriteLine("Cancelled.");
            return ExitCode.Cancelled;
        }
        catch (OptionsValidationException ex)
        {
            error.WriteLine($"error: {string.Join("; ", ex.Failures)}");
            return ExitCode.Failure;
        }
        catch (InvalidOperationException ex)
        {
            error.WriteLine($"error: Trex could not start or complete the operation. {(options.Verbose ? ex.Message : "Use --verbose for detail.")}");
            return ExitCode.Failure;
        }
        catch (Exception ex)
        {
            error.WriteLine($"error: unexpected failure ({ex.GetType().Name}). {(options.Verbose ? ex.Message : "Use --verbose for detail.")}");
            return ExitCode.Failure;
        }
    }

    private static IHost Build(CliOptions options, Action<IServiceCollection>? configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());

        // Logs go to standard error so that standard output stays machine readable.
        builder.Logging.AddSimpleConsole(o => o.SingleLine = true);
        builder.Services.Configure<Microsoft.Extensions.Logging.Console.ConsoleLoggerOptions>(
            o => o.LogToStandardErrorThreshold = LogLevel.Trace);
        builder.Logging.SetMinimumLevel(options.Verbose ? LogLevel.Debug : LogLevel.Information);

        builder.Services.AddOptions<TrexOptions>()
            .Configure(o => o.ConfigPath = options.ConfigPath
                ?? Environment.GetEnvironmentVariable("TREX_CONFIG")
                ?? "trex.config.json")
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConfigPath), "The configuration path cannot be blank.");
        builder.Services.AddTrex(p => p.GetRequiredService<IOptions<TrexOptions>>().Value.ConfigPath);
        builder.Services.AddToolchain();
        builder.Services.AddAssessment();
        configure?.Invoke(builder.Services);
        return builder.Build();
    }

    private sealed class Commandline
    {
        private readonly IServiceProvider _services;
        private readonly CliOptions _options;
        private readonly TextWriter _output;
        private readonly TextWriter _error;
        private readonly IAnsiConsole _console;

        // Whoever can run the process and read the store is the local operator.
        private readonly ClaimsPrincipal _caller =
            new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, Environment.UserName) }, "local"));

        public Commandline(IServiceProvider services, CliOptions options, TextWriter output, TextWriter error)
        {
            _services = services;
            _options = options;
            _output = output;
            _error = error;
            _console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(output) });
            _console.Profile.Width = 240;
        }

        public async Task<int> RunAsync(CancellationToken cancellationToken)
        {
            var configurations = _services.GetRequiredService<ConfigurationService>();
            switch (_options.Command, _options.Action)
            {
                case ("config", "save"):
                    {
                        var (configuration, code) = Read(_options.From!);
                        return configuration is null
                            ? code
                            : Report(await configurations.SaveAsync(configuration, _caller, cancellationToken), _ => Line("Configuration saved."));
                    }

                case ("config", "validate") when _options.From is not null:
                    {
                        var (configuration, code) = Read(_options.From);
                        if (configuration is null)
                        {
                            return code;
                        }

                        var errors = configuration.Validate();
                        Diagnose(errors);
                        if (errors.Count > 0)
                        {
                            return ExitCode.Failure;
                        }

                        Line("Configuration is valid.");
                        return ExitCode.Success;
                    }

                case ("config", "validate"):
                    return Report(await configurations.LoadAsync(_caller, cancellationToken), _ => Line("Configuration is valid."));

                case ("config", "show"):
                    return Report(await configurations.LoadAsync(_caller, cancellationToken), Show);

                case ("config", "delete"):
                    return Report(await configurations.DeleteAsync(_caller, cancellationToken), _ => Line("Configuration deleted."));

                case ("toolchain", "self-test"):
                    {
                        var loaded = await configurations.LoadAsync(_caller, cancellationToken);
                        // The self-test checks the image before an assessment is configured, so a
                        // missing saved configuration means "all catalogue defaults".
                        var configuration = loaded.Succeeded ? loaded.Value! : new Configuration
                        {
                            Organisation = new Organisation { Name = "Self-test", BusinessEmail = "self-test@example.org" },
                            Infrastructure = new Infrastructure { Scope = "self-test" },
                        };
                        var report = await _services.GetRequiredService<ToolchainSelfTest>()
                            .RunAsync(configuration, Environment.GetEnvironmentVariable("TREX_CANDIDATE") ?? "local", cancellationToken);
                        Emit(report, () =>
                        {
                            foreach (var entry in report.Entries)
                            {
                                Line($"{entry.ToolName}: {(entry.EvidencePresent ? "evidenced" : "no evidence")} - {entry.Detail}");
                            }

                            Line(report.Passed ? "Self-test PASSED." : "Self-test FAILED.");
                        });
                        return report.Passed ? ExitCode.Success : ExitCode.Failure;
                    }

                case ("toolchain", "verify"):
                    {
                        var assessments = _services.GetRequiredService<AssessmentService>();
                        var result = await assessments.VerifyToolchainAsync(_caller, cancellationToken: cancellationToken);
                        var code = Report(result, tools => Emit(tools, () =>
                        {
                            foreach (var tool in tools)
                            {
                                var detail = string.Join(" · ", new[]
                                {
                                    tool.Version is null ? null : $"version {tool.Version}",
                                    tool.Message,
                                    $"checked {tool.CheckedAt:yyyy-MM-dd HH:mm:ss}Z",
                                }.Where(part => part is not null));
                                Line($"{tool.Name}: {tool.Status} ({detail})");
                            }
                        }));

                        var broken = result.Value?.Any(t => t.Status is ToolStatus.MissingDependency or ToolStatus.Misconfigured or ToolStatus.Unknown);
                        return broken == true ? ExitCode.Failure : code;
                    }

                case ("assess", "status"):
                    {
                        if (_options.RunId is null)
                        {
                            _error.WriteLine("error: --run <id> is required.");
                            return ExitCode.Usage;
                        }

                        var run = await _services.GetRequiredService<AssessmentCoordinator>().GetAsync(_options.RunId);
                        if (run is null)
                        {
                            _error.WriteLine($"error: no assessment run {_options.RunId}.");
                            return ExitCode.Failure;
                        }

                        Emit(run, () =>
                        {
                            Line($"Assessment {run.AssessmentId}: {run.Status}");
                            foreach (var group in run.Groups)
                            {
                                Line($"  {group.Name}: {group.Status}");
                            }
                        });
                        return ExitCode.Success;
                    }

                case ("assess", "cancel"):
                    {
                        if (_options.RunId is null)
                        {
                            _error.WriteLine("error: --run <id> is required.");
                            return ExitCode.Usage;
                        }

                        await _services.GetRequiredService<AssessmentCoordinator>().CancelAsync(_options.RunId);
                        Line($"Cancellation requested for {_options.RunId}.");
                        return ExitCode.Success;
                    }

                default:
                    {
                        var assessments = _services.GetRequiredService<AssessmentService>();
                        var result = await assessments.RunAsync(
                            _caller, _options.AcknowledgeAuthorisation, cancellationToken: cancellationToken);
                        if (!_options.AcknowledgeAuthorisation)
                        {
                            _error.WriteLine("hint: add --acknowledge-authorisation.");
                        }

                        // The host owns the run; wait for its terminal state from the store.
                        var final = result.Value;
                        while (final is { Status: AssessmentStatus.InProgress })
                        {
                            await Task.Delay(200, cancellationToken);
                            final = await _services.GetRequiredService<AssessmentCoordinator>().GetAsync(final.AssessmentId);
                        }

                        var code = Report(result, _ => Emit(final!, () => Line($"Assessment {final!.Status}.")));
                        return final?.Status switch
                        {
                            null or AssessmentStatus.Completed => code,
                            AssessmentStatus.Cancelled => ExitCode.Cancelled,
                            _ => ExitCode.Failure,
                        };
                    }
            }
        }

        private (Configuration?, int) Read(string path)
        {
            try
            {
                var configuration = JsonSerializer.Deserialize<Configuration>(File.ReadAllText(path), ConfigurationJson.Options);
                if (configuration is not null)
                {
                    return (configuration, ExitCode.Success);
                }

                _error.WriteLine("error: the input holds no configuration.");
            }
            catch (JsonException ex)
            {
                // The parser message can quote the input, so give the position only.
                _error.WriteLine($"error: the input is not a configuration document (line {ex.LineNumber}, path {ex.Path}).");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                _error.WriteLine("error: the input file cannot be read.");
            }

            return (null, ExitCode.Failure);
        }

        private int Report<T>(OperationResult<T> result, Action<T> success)
        {
            if (result.Succeeded)
            {
                success(result.Value!);
                return ExitCode.Success;
            }

            Diagnose(result.Errors);
            return result.Status switch
            {
                OperationStatus.Unavailable => ExitCode.Unavailable,
                OperationStatus.Denied => ExitCode.Denied,
                _ => ExitCode.Failure,
            };
        }

        private void Diagnose(IEnumerable<ConfigurationError> errors)
        {
            foreach (var problem in errors)
            {
                _error.WriteLine($"error: {Printable(problem.ToString())}");
            }
        }

        private void Emit<T>(T value, Action text)
        {
            if (_options.Output == "json")
            {
                _output.WriteLine(JsonSerializer.Serialize(value, ConfigurationJson.Options));
            }
            else
            {
                text();
            }
        }

        private void Show(Configuration configuration) => Emit(configuration, () =>
        {
            var organisation = configuration.Organisation;
            Line($"Organisation: {organisation.Name}");
            Line($"Business email: {organisation.BusinessEmail}");
            Line($"Website: {organisation.Website ?? "none"}");
            Line($"Scope: {configuration.Infrastructure.Scope}");
            Line($"Exclusions: {string.Join(", ", configuration.Infrastructure.Exclusions)}");
            Line($"Services: {configuration.Infrastructure.Services.Count}");
            Line($"Tools: {configuration.ToolConfigurations.Count}");
        });

        private void Line(string text) => _console.WriteLine(Printable(text));

        /// <summary>Stored values must not be able to drive the terminal.</summary>
        private static string Printable(string text) => string.Concat(text.Select(c => char.IsControl(c) ? ' ' : c));
    }
}
