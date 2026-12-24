using Microsoft.Extensions.DependencyInjection;

namespace CyberAus.Trex.Services;

public static class Registration
{
    /// <summary>The services every host shares. Add <see cref="IToolchainVerifier"/> and
    /// <see cref="IAssessmentCoordinator"/> implementations beside them.</summary>
    public static IServiceCollection AddTrex(
        this IServiceCollection services, Func<IServiceProvider, string> configurationPath, AccessOptions? access = null)
    {
        services.AddSingleton<IConfigurationProvider>(p => new FileConfigurationProvider(configurationPath(p)));
        services.AddSingleton<IAccessPolicy>(new ClaimsAccessPolicy(access ?? new AccessOptions()));
        services.AddSingleton<ConfigurationService>();
        services.AddSingleton<AssessmentService>();
        return services;
    }
}
