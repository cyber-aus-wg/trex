using CyberAus.Trex;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CyberAus.Trex.Assessment;

public static class Registration
{
    /// <summary>Registers the 202 assessment services beside <c>AddTrex</c> and <c>AddToolchain</c>.</summary>
    public static IServiceCollection AddAssessment(this IServiceCollection services,
        Func<IServiceProvider, string>? runStoreRoot = null)
    {
        services.AddSingleton<IInventorySource, ConfigurationInventorySource>();
        foreach (var evaluatorType in new[]
                 { typeof(InfrastructureEvaluator), typeof(WebEvaluator), typeof(EmailEvaluator),
                   typeof(CloudEvaluator), typeof(IdentityEvaluator), typeof(SoftwareEvaluator),
                   typeof(ContainersEvaluator), typeof(ResilienceEvaluator) })
        {
            services.AddSingleton(typeof(IAreaEvaluator), evaluatorType);
        }

        services.AddSingleton<IAssessmentRunStore>(p => new FileAssessmentRunStore(
            runStoreRoot?.Invoke(p) ?? Environment.GetEnvironmentVariable("TREX_RUNS") ?? "trex-runs"));
        services.AddSingleton<AssessmentHistoryService>();
        services.AddSingleton<AssessmentCoordinator>(p => new AssessmentCoordinator(
            p.GetServices<IInventorySource>().ToList(),
            p.GetServices<IAreaEvaluator>().ToList(),
            p.GetRequiredService<IAssessmentRunStore>(),
            () => DateTimeOffset.UtcNow,
            p.GetRequiredService<ILogger<AssessmentCoordinator>>()));
        services.AddSingleton<IAssessmentCoordinator>(p => p.GetRequiredService<AssessmentCoordinator>());
        return services;
    }
}
