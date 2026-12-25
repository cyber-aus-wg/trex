using System.Security.Claims;
using System.Text.Json;
using CyberAus.Trex;
using CyberAus.Trex.Api;
using CyberAus.Trex.Assessment;
using CyberAus.Trex.Reporting;
using CyberAus.Trex.Services;
using CyberAus.Trex.Toolchain;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});
builder.Services.Configure<TrexApiOptions>(builder.Configuration.GetSection("Trex"));
var options = builder.Configuration.GetSection("Trex").Get<TrexApiOptions>() ?? new TrexApiOptions();
builder.Services.AddTrex(_ => options.ConfigPath, options.Access);
builder.Services.AddToolchain();
builder.Services.AddAssessment(_ => options.RunStoreRoot);
builder.Services.AddReporting(_ => options.DocumentStoreRoot);

// The local operator, as in the CLI: whoever can run the process and read the stores.
builder.Services.AddSingleton(new ClaimsPrincipal(
    new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, Environment.UserName) }, "local")));
builder.Services.Configure<JsonOptions>(o => o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);
builder.Logging.AddSimpleConsole(o => o.SingleLine = true);

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions { ServeUnknownFileTypes = true });
app.MapFallbackToFile("index.html");
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

static IResult From<T>(OperationResult<T> result, Func<T, IResult> ok) => result.Status switch
{
    OperationStatus.Succeeded => ok(result.Value!),
    OperationStatus.Invalid => Results.BadRequest(result.Errors.Select(e => e.ToString())),
    OperationStatus.NotFound => Results.NotFound(result.Errors.Select(e => e.ToString())),
    OperationStatus.Denied => Results.StatusCode(StatusCodes.Status403Forbidden),
    OperationStatus.Unavailable => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
    _ => Results.InternalServerError(result.Errors.Select(e => e.ToString())),
};

app.MapGet("/api/config", async (ConfigurationService configurations, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await configurations.LoadAsync(caller, ct), value => Results.Ok(value)));

app.MapPut("/api/config", async (Configuration configuration, ConfigurationService configurations, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await configurations.SaveAsync(configuration, caller, ct), _ => Results.Ok()));

app.MapDelete("/api/config", async (ConfigurationService configurations, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await configurations.DeleteAsync(caller, ct), _ => Results.Ok()));

app.MapPost("/api/config/validate", async (Configuration configuration, CancellationToken ct) =>
{
    var errors = configuration.Validate();
    return errors.Count == 0 ? Results.Ok() : Results.BadRequest(errors.Select(e => e.ToString()));
});

app.MapGet("/api/tools", async (AssessmentService assessments, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await assessments.VerifyToolchainAsync(caller, cancellationToken: ct), Results.Ok));

app.MapPost("/api/assessments", async (StartRequest request, AssessmentService assessments, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await assessments.RunAsync(caller, request.AuthorisationAcknowledged, cancellationToken: ct),
        run => Results.Accepted($"/api/assessments/{run.AssessmentId}", run)));

app.MapGet("/api/assessments/{id}", async (string id, AssessmentCoordinator coordinator) =>
    await coordinator.GetAsync(id) is { } run ? Results.Ok(run) : Results.NotFound());

app.MapPost("/api/assessments/{id}/cancel", async (string id, AssessmentCoordinator coordinator) =>
{
    await coordinator.CancelAsync(id);
    return Results.Accepted();
});

app.MapGet("/api/history", async (ReportingService reporting, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await reporting.HistoryAsync(caller, ct), Results.Ok));

app.MapGet("/api/reports/{runId}/summary", async (string runId, ReportingService reporting, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await reporting.SummaryAsync(runId, caller, ct), Results.Ok));

app.MapGet("/api/reports/{runId}/coverage", async (string runId, ReportingService reporting, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await reporting.CoverageAsync(runId, caller, ct), Results.Ok));

app.MapGet("/api/reports/{runId}/findings", async (string runId, string? severity, string? category, string? search,
    int page, int pageSize, ReportingService reporting, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await reporting.FindingsAsync(runId, severity, category, search,
        page <= 0 ? 1 : page, pageSize <= 0 ? 20 : pageSize, caller, ct), Results.Ok));

app.MapGet("/api/reports/{runId}/actions", async (string runId, ReportingService reporting, ClaimsPrincipal caller, CancellationToken ct) =>
    From(await reporting.ActionsAsync(runId, caller, ct), Results.Ok));

app.MapGet("/api/reports/{runId}/export", async (string runId, string format, bool includeEvidence,
    ReportGenerator generator, IAccessPolicy access, ClaimsPrincipal caller, CancellationToken ct) =>
{
    if (!Enum.TryParse<ReportFormat>(format, ignoreCase: true, out var parsed))
    {
        return Results.BadRequest(new[] { $"Unsupported format '{format}'." });
    }

    if (!access.IsAllowed(caller))
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    var result = await generator.GenerateAsync(runId, new ExportRequest(parsed, includeEvidence), ct).ConfigureAwait(false);
    return result.Supported
        ? Results.File(result.Content!, result.ContentType!, $"trex-{runId}.{Extension(parsed)}")
        : Results.BadRequest(new[] { result.Error ?? "Export is not supported." });
});

static string Extension(ReportFormat format) => format switch
{
    ReportFormat.HdfJson => "json",
    ReportFormat.Html => "html",
    ReportFormat.Csv => "csv",
    ReportFormat.Pdf => "pdf",
    ReportFormat.RemediationCsv => "remediation.csv",
    _ => "bin",
};

app.Run();

public sealed record StartRequest(bool AuthorisationAcknowledged);

public sealed class TrexApiOptions
{
    public string ConfigPath { get; set; } = "trex.config.json";
    public string RunStoreRoot { get; set; } = "trex-runs";
    public string DocumentStoreRoot { get; set; } = "trex-documents";
    public string EvidenceRoot { get; set; } = "trex-evidence";
    public AccessOptions? Access { get; set; }
}

public partial class Program;
