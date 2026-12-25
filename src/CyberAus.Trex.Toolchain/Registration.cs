using CyberAus.Trex;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CyberAus.Trex.Toolchain;

public static class Registration
{
    /// <summary>Registers the 201 toolchain services beside <c>AddTrex</c>.</summary>
    public static IServiceCollection AddToolchain(this IServiceCollection services,
        Func<IServiceProvider, string>? evidenceRoot = null, Func<IServiceProvider, string>? fixturesRoot = null)
    {
        services.AddSingleton<IExecutableProbe, SystemExecutableProbe>();
        services.AddSingleton<IProcessRunner, SystemProcessRunner>();
        services.AddSingleton<IToolchainVerifier>(p => new ToolchainVerifier(
            p.GetRequiredService<IExecutableProbe>(), () => DateTimeOffset.UtcNow));
        services.AddSingleton<IEvidenceStore>(p => new FileEvidenceStore(
            evidenceRoot?.Invoke(p) ?? Environment.GetEnvironmentVariable("TREX_EVIDENCE") ?? "trex-evidence"));
        services.AddSingleton<IToolRunner>(p => new ToolRunner(
            p.GetRequiredService<IProcessRunner>(), p.GetRequiredService<IEvidenceStore>(),
            () => DateTimeOffset.UtcNow, p.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ToolRunner>>()));
        // AddSingleton, not TryAddSingleton: each adapter is a distinct implementation.
        foreach (var adapterType in new[]
                 { typeof(TrivyAdapter), typeof(SyftAdapter), typeof(OsvScannerAdapter), typeof(GitleaksAdapter),
                   typeof(NaabuAdapter), typeof(ConftestAdapter), typeof(GossAdapter),
                   typeof(NmapXmlAdapter), typeof(CheckovAdapter) })
        {
            services.AddSingleton(typeof(IToolAdapter), adapterType);
        }

        services.AddSingleton<ToolchainSelfTest>(p => new ToolchainSelfTest(
            p.GetRequiredService<IToolchainVerifier>(),
            p.GetRequiredService<IToolRunner>(),
            p.GetRequiredService<IProcessRunner>(),
            p.GetRequiredService<IEvidenceStore>(),
            p.GetServices<IToolAdapter>().ToList(),
            fixturesRoot?.Invoke(p) ?? Environment.GetEnvironmentVariable("TREX_FIXTURES") ?? "tests/fixtures/tools",
            () => DateTimeOffset.UtcNow));
        return services;
    }
}
