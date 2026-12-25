using Xunit;
using System.Diagnostics;
using Microsoft.Playwright;

namespace CyberAus.Trex.Browser.Tests;

/// <summary>Publishes the API (with the Web client in wwwroot) once, starts it on a free port,
/// and drives it with headless Chrome.</summary>
public sealed class BrowserFixture : IAsyncLifetime
{
    public string BaseUrl { get; private set; } = string.Empty;
    public IPlaywright Playwright { get; private set; } = null!;
    public IBrowser Browser { get; private set; } = null!;

    private Process? _host;
    private readonly string _root = Directory.CreateTempSubdirectory("trex-browser-").FullName;

    public async Task InitializeAsync()
    {
        var repoRoot = FindRepoRoot();
        var publish = Path.Combine(_root, "publish");
        Run("dotnet", $"publish {Path.Combine(repoRoot, "src/CyberAus.Trex.Api/CyberAus.Trex.Api.csproj")} -c Release -o {publish}", repoRoot);
        // The publish includes the Web client only if wwwroot was present; publish the Web
        // client into it explicitly so the browser tests exercise the real assembly.
        var webPublish = Path.Combine(_root, "web");
        Run("dotnet", $"publish {Path.Combine(repoRoot, "src/CyberAus.Trex.Web/CyberAus.Trex.Web.csproj")} -c Release -o {webPublish}", repoRoot);
        Directory.CreateDirectory(Path.Combine(publish, "wwwroot"));
        CopyDirectory(Path.Combine(webPublish, "wwwroot"), Path.Combine(publish, "wwwroot"));

        var port = FreePort();
        BaseUrl = $"http://127.0.0.1:{port}/";
        _host = new Process
        {
            StartInfo = new ProcessStartInfo(Path.Combine(publish, "CyberAus.Trex.Api"))
            {
                WorkingDirectory = publish,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            },
        };
        _host.StartInfo.Environment["ASPNETCORE_URLS"] = BaseUrl;
        _host.StartInfo.Environment["TREX_CONFIG"] = Path.Combine(_root, "trex.config.json");
        _host.StartInfo.Environment["TREX_RUNS"] = Path.Combine(_root, "runs");
        _host.StartInfo.Environment["TREX_DOCUMENTS"] = Path.Combine(_root, "documents");
        _host.Start();
        using var http = new HttpClient();
        for (var attempt = 0; attempt < 60; attempt++)
        {
            try
            {
                if ((await http.GetAsync(BaseUrl + "api/health")).IsSuccessStatusCode)
                {
                    break;
                }
            }
            catch (HttpRequestException)
            {
                // Host still starting.
            }

            await Task.Delay(500);
        }

        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            ExecutablePath = "/usr/bin/google-chrome",
            Args = new[] { "--no-sandbox", "--disable-dev-shm-usage" },
        });
    }

    public async Task<IPage> NewPageAsync()
    {
        var context = await Browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1440, Height = 900 },
        });
        return await context.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.CloseAsync();
        }

        Playwright?.Dispose();
        _host?.Kill(entireProcessTree: true);
        _host?.WaitForExit(5000);
        Directory.Delete(_root, recursive: true);
    }

    private static void Run(string fileName, string arguments, string workingDirectory)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo(fileName, arguments)
            {
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
            },
        };
        process.Start();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"{fileName} {arguments} failed with exit code {process.ExitCode}.");
        }
    }

    private static void CopyDirectory(string source, string destination)
    {
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    private static int FreePort()
    {
        using var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork,
            System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
        socket.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 0));
        return ((System.Net.IPEndPoint)socket.LocalEndPoint).Port;
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Trex.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}

[CollectionDefinition("browser")]
public sealed class BrowserCollection : ICollectionFixture<BrowserFixture> { }
