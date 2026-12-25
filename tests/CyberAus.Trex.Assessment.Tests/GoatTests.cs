using System.Net;
using System.Net.Sockets;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Assessment.Tests;

/// <summary>202-R02 · T10: the same benign transaction through direct and OpenWAF paths is
/// compared by application-side evidence on the same instance. Status alone never proves it.</summary>
public sealed class GoatTests
{
    private static GoatObservation Obs(string path, string instance = "goat-1", int status = 200,
        string marker = "workflow-complete", bool completed = true) =>
        new(instance, path, status, marker, completed);

    [Fact]
    public void SameInstanceBothPathsCompletingIsAMatch()
    {
        var comparison = GoatComparer.Compare([Obs("direct"), Obs("waf")], "goat-1", "workflow-complete");
        comparison.Status.ShouldBe(GoatComparisonStatus.Match);
        comparison.InstanceId.ShouldBe("goat-1");
    }

    [Fact]
    public void DifferentInstanceIsInconclusive()
    {
        var comparison = GoatComparer.Compare([Obs("direct", instance: "goat-1"), Obs("waf", instance: "goat-2")], "goat-1", "workflow-complete");
        comparison.Status.ShouldBe(GoatComparisonStatus.Inconclusive);
        comparison.Detail.ShouldContain("instance");
    }

    [Fact]
    public void MissingPathIsInconclusive()
    {
        GoatComparer.Compare([Obs("direct")], "goat-1", "workflow-complete").Status.ShouldBe(GoatComparisonStatus.Inconclusive);
    }

    [Fact]
    public void BlockedBenignWorkflowOnWafPathIsAMismatch()
    {
        var comparison = GoatComparer.Compare([Obs("direct"), Obs("waf", status: 403, completed: false)], "goat-1", "workflow-complete");
        comparison.Status.ShouldBe(GoatComparisonStatus.Mismatch);
    }

    [Fact]
    public void StatusAloneDoesNotProveCompletion()
    {
        var comparison = GoatComparer.Compare(
            [Obs("direct", marker: "login-page", completed: false), Obs("waf", marker: "login-page", completed: false)],
            "goat-1", "workflow-complete");
        comparison.Status.ShouldBe(GoatComparisonStatus.Mismatch);
    }

    [Fact]
    public async Task RealHttpTransportComparesBothPathsAgainstALocalGoat()
    {
        using var goat = new LocalGoat();
        var transport = new GoatHttpTransport(goat.BaseAddress);
        var observations = new[]
        {
            await transport.RunWorkflowAsync("direct"),
            await transport.RunWorkflowAsync("waf"),
        };
        GoatComparer.Compare(observations, "goat-local", "workflow-complete").Status.ShouldBe(GoatComparisonStatus.Match);
    }

    /// <summary>Controlled Goat stand-in: both paths run the same workflow on one instance and
    /// answer with the application-side marker, like the real Goat test environment.</summary>
    private sealed class LocalGoat : IDisposable
    {
        public Uri BaseAddress { get; }

        private readonly HttpListener _listener;
        private readonly CancellationTokenSource _stop = new();

        public LocalGoat()
        {
            var port = FreePort();
            BaseAddress = new Uri($"http://127.0.0.1:{port}/");
            _listener = new HttpListener { Prefixes = { BaseAddress.AbsoluteUri } };
            _listener.Start();
            _ = Task.Run(async () =>
            {
                while (!_stop.IsCancellationRequested)
                {
                    try
                    {
                        var context = await _listener.GetContextAsync().ConfigureAwait(false);
                        var body = context.Request.Url is { } requestUrl && requestUrl.AbsolutePath.Contains("/workflow", StringComparison.Ordinal)
                            ? "workflow-complete"
                            : "not-found";
                        var bytes = System.Text.Encoding.UTF8.GetBytes(body);
                        context.Response.StatusCode = body == "workflow-complete" ? 200 : 404;
                        context.Response.Headers["X-Goat-Instance"] = "goat-local";
                        await context.Response.OutputStream.WriteAsync(bytes, _stop.Token).ConfigureAwait(false);
                        context.Response.Close();
                    }
                    catch (HttpListenerException) when (_stop.IsCancellationRequested)
                    {
                        return;
                    }
                }
            });
        }

        private static int FreePort()
        {
            using var socket = new System.Net.Sockets.Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            return ((IPEndPoint)socket.LocalEndPoint).Port;
        }

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Stop();
            _listener.Close();
        }
    }
}
