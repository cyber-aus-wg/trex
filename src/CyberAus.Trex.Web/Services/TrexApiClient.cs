using System.Net.Http.Json;
using System.Text.Json;
using CyberAus.Trex;

namespace CyberAus.Trex.Web.Services;

/// <summary>Typed client over the Minimal API. The browser never touches providers or
/// credentials; every operation goes through the server's shared services.</summary>
public sealed class TrexApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public TrexApiClient(HttpClient http) => _http = http ?? throw new ArgumentNullException(nameof(http));

    public async Task<Configuration?> GetConfigurationAsync(CancellationToken cancellationToken = default) =>
        await _http.GetFromJsonAsync<Configuration>("/api/config", Json, cancellationToken).ConfigureAwait(false);

    public Task<HttpResponseMessage> SaveConfigurationAsync(Configuration configuration, CancellationToken cancellationToken = default) =>
        _http.PutAsJsonAsync("/api/config", configuration, Json, cancellationToken);

    public async Task<IReadOnlyList<ToolReadiness>> VerifyToolsAsync(CancellationToken cancellationToken = default) =>
        (await _http.GetFromJsonAsync<List<ToolReadiness>>("/api/tools", Json, cancellationToken).ConfigureAwait(false))
            ?? new List<ToolReadiness>();

    public async Task<AssessmentProgress?> StartAssessmentAsync(bool acknowledged, CancellationToken cancellationToken = default) =>
        await _http.PostAsJsonAsync("/api/assessments", new { authorisationAcknowledged = acknowledged }, Json, cancellationToken)
            .ConfigureAwait(false) is { } response && response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<AssessmentProgress>(Json, cancellationToken).ConfigureAwait(false)
            : null;

    public async Task<AssessmentProgress?> GetRunAsync(string runId, CancellationToken cancellationToken = default) =>
        await _http.GetFromJsonAsync<AssessmentProgress>($"/api/assessments/{runId}", Json, cancellationToken)
            .ConfigureAwait(false);

    public Task CancelRunAsync(string runId, CancellationToken cancellationToken = default) =>
        _http.PostAsync($"/api/assessments/{runId}/cancel", null, cancellationToken);
}
