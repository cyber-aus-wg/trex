using System.Text;
using CyberAus.Trex.Hdf;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Reporting.Tests;

/// <summary>203-R04 · T14: every supported export is generated from the selected run and
/// inspected by content, not by extension. Unsupported combinations are refused.</summary>
public sealed class ExportTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("trex-exports-").FullName;
    private readonly FileRunDocumentStore _store;
    private readonly ReportGenerator _generator;

    public ExportTests()
    {
        _store = new FileRunDocumentStore(_root);
        _generator = new ReportGenerator(_store, new ComparisonService());
        var fixture = (string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "reporting", name));
        _store.SaveAsync(new RunDocumentBundle("11111111-1111-4111-8111-111111111111",
            fixture("baseline.json"), fixture("system.json"), fixture("plan.json"), fixture("results-run1.json")))
            .GetAwaiter().GetResult();
    }

    private const string RunId = "11111111-1111-4111-8111-111111111111";

    [Fact]
    public async Task HdfJsonExportIsTheValidatedSelectedRun()
    {
        var result = await _generator.GenerateAsync(RunId, new ExportRequest(ReportFormat.HdfJson));
        result.Supported.ShouldBeTrue();
        result.ContentType.ShouldBe("application/json");
        HdfValidator.Validate(HdfDocumentType.Results, Encoding.UTF8.GetString(result.Content!)).IsValid.ShouldBeTrue();
        Encoding.UTF8.GetString(result.Content!).ShouldContain(RunId);
    }

    [Fact]
    public async Task HtmlExportContainsSummaryFindingsAndLimitations()
    {
        var result = await _generator.GenerateAsync(RunId, new ExportRequest(ReportFormat.Html));
        var html = Encoding.UTF8.GetString(result.Content!);
        html.ShouldStartWith("<!DOCTYPE html>");
        html.ShouldContain("22"); // failed results count
        html.ShouldContain("REQ-UPDATE-1");
        html.ShouldContain("apply-os-updates");
        html.ShouldContain("#missing-baseline");
    }

    [Fact]
    public async Task HtmlEscapesHostileFixtureContent()
    {
        var store = new FileRunDocumentStore(_root);
        var results = """{"id":"44444444-4444-4444-8444-444444444444","baselines":[{"name":"b","requirements":[{"id":"R1","impact":0.5,"tags":{},"descriptions":[{"label":"default","data":"<script>alert(1)</script>"}],"results":[{"status":"failed","codeDesc":"x","startTime":"2026-12-25T09:00:00Z"}]}]}]}""";
        await store.SaveAsync(new RunDocumentBundle("44444444-4444-4444-8444-444444444444",
            """{"name":"b","requirements":[{"id":"R1","impact":0.5,"tags":{},"descriptions":[{"label":"default","data":"d"}]}]}""",
            """{"name":"s","components":[{"componentId":"10000000-0000-4000-8000-000000000001","name":"h","type":"host"}]}""",
            """{"name":"p","assessments":[{"baselineRef":"#b","description":"d"}]}""", results));
        var generator = new ReportGenerator(store, new ComparisonService());
        var html = Encoding.UTF8.GetString((await generator.GenerateAsync("44444444-4444-4444-8444-444444444444", new ExportRequest(ReportFormat.Html))).Content!);
        html.ShouldNotContain("<script>alert(1)</script>");
        html.ShouldContain("&lt;script&gt;");
    }

    [Fact]
    public async Task CsvExportListsFindingsWithCounts()
    {
        var result = await _generator.GenerateAsync(RunId, new ExportRequest(ReportFormat.Csv));
        var lines = Encoding.UTF8.GetString(result.Content!).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines[0].ShouldContain("requirementId");
        lines.Length.ShouldBe(23, "header + 22 failed findings");
    }

    [Fact]
    public async Task PdfExportIsAPdfWithTheRunContent()
    {
        var result = await _generator.GenerateAsync(RunId, new ExportRequest(ReportFormat.Pdf));
        result.Supported.ShouldBeTrue();
        var text = Encoding.ASCII.GetString(result.Content!);
        text.ShouldStartWith("%PDF-");
        text.ShouldContain("REQ-UPDATE-1");
        text.ShouldContain("%%EOF");
    }

    [Fact]
    public async Task RemediationCsvGroupsByAction()
    {
        var result = await _generator.GenerateAsync(RunId, new ExportRequest(ReportFormat.RemediationCsv));
        var lines = Encoding.UTF8.GetString(result.Content!).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Length.ShouldBe(3, "header + 2 actions");
        Encoding.UTF8.GetString(result.Content!).ShouldContain("apply-os-updates");
    }

    [Fact]
    public async Task EvidenceInclusionIsSupportedOnlyWhereItCanBeEmbedded()
    {
        (await _generator.GenerateAsync(RunId, new ExportRequest(ReportFormat.Pdf, IncludeEvidence: true))).Supported
            .ShouldBeFalse();
        (await _generator.GenerateAsync(RunId, new ExportRequest(ReportFormat.Html, IncludeEvidence: true))).Supported
            .ShouldBeTrue();
    }

    [Fact]
    public async Task UnknownRunIsRejected()
    {
        await Should.ThrowAsync<InvalidOperationException>(() =>
            _generator.GenerateAsync("00000000-0000-0000-0000-000000000000", new ExportRequest(ReportFormat.Html)));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
