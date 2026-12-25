using System.Net.Http.Json;

namespace CyberAus.Trex.Assessment;

public enum GoatComparisonStatus { Match, Mismatch, Inconclusive }

/// <summary>Application-side evidence from one Goat path. The body marker, not the status
/// code alone, is what proves the workflow ran.</summary>
public sealed record GoatObservation(string InstanceId, string Path, int StatusCode, string BodyMarker, bool WorkflowCompleted);

public interface IGoatTransport
{
    Task<GoatObservation> RunWorkflowAsync(string path, CancellationToken cancellationToken = default);
}

public sealed record GoatComparison(string InstanceId, IReadOnlyList<GoatObservation> Observations,
    GoatComparisonStatus Status, string Detail);

public static class GoatComparer
{
    public static GoatComparison Compare(
        IReadOnlyList<GoatObservation> observations, string expectedInstanceId, string expectedMarker)
    {
        ArgumentNullException.ThrowIfNull(observations);
        if (observations.Count < 2
            || !observations.Any(o => o.Path == "direct") || !observations.Any(o => o.Path == "waf"))
        {
            return new GoatComparison(expectedInstanceId, observations, GoatComparisonStatus.Inconclusive,
                "Both direct and OpenWAF paths must be observed before comparing.");
        }

        if (observations.Any(o => o.InstanceId != expectedInstanceId))
        {
            return new GoatComparison(expectedInstanceId, observations, GoatComparisonStatus.Inconclusive,
                "The paths did not run on the expected application instance.");
        }

        var incomplete = observations.Where(o => !o.WorkflowCompleted || o.BodyMarker != expectedMarker).ToArray();
        return incomplete.Length > 0
            ? new GoatComparison(expectedInstanceId, observations, GoatComparisonStatus.Mismatch,
                $"Benign workflow did not complete on path(s): {string.Join(", ", incomplete.Select(o => o.Path))}.")
            : new GoatComparison(expectedInstanceId, observations, GoatComparisonStatus.Match,
                "Both paths completed the benign workflow on the same instance.");
    }
}

/// <summary>Runs the benign workflow against a controlled Goat over HTTP. The response body
/// marker and the instance header are the evidence; the status code is recorded, not trusted.</summary>
public sealed class GoatHttpTransport : IGoatTransport
{
    private readonly Uri _baseAddress;
    private readonly HttpClient _http;

    public GoatHttpTransport(Uri baseAddress)
    {
        ArgumentNullException.ThrowIfNull(baseAddress);
        _baseAddress = baseAddress;
        _http = new HttpClient { BaseAddress = baseAddress };
    }

    public async Task<GoatObservation> RunWorkflowAsync(string path, CancellationToken cancellationToken = default)
    {
        using var response = await _http.GetAsync(new Uri(_baseAddress, $"{path}/workflow"), cancellationToken)
            .ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var marker = body.Trim();
        var instance = response.Headers.TryGetValues("X-Goat-Instance", out var values)
            ? values.FirstOrDefault() ?? string.Empty
            : string.Empty;
        return new GoatObservation(instance, path, (int)response.StatusCode, marker,
            (int)response.StatusCode == 200 && marker.Length > 0);
    }
}
