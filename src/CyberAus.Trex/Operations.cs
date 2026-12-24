using System.Security.Claims;
using Microsoft.Extensions.Logging;

namespace CyberAus.Trex;

public enum OperationStatus { Succeeded, Invalid, Denied, NotFound, Unavailable, Failed }

public sealed class OperationResult<T>
{
    private OperationResult(OperationStatus status, T? value, IReadOnlyList<ConfigurationError> errors)
    {
        Status = status;
        Value = value;
        Errors = errors;
    }

    public OperationStatus Status { get; }
    public T? Value { get; }
    public IReadOnlyList<ConfigurationError> Errors { get; }
    public bool Succeeded => Status == OperationStatus.Succeeded;

    public static OperationResult<T> Success(T value) =>
        new(OperationStatus.Succeeded, value, Array.Empty<ConfigurationError>());

    public static OperationResult<T> Failure(OperationStatus status, IReadOnlyList<ConfigurationError> errors) =>
        new(status, default, errors);

    public static OperationResult<T> Failure(OperationStatus status, string path, string message) =>
        Failure(status, new[] { new ConfigurationError(path, message) });
}

/// <summary>Claim a caller must hold. With no claim type configured, the local operator is allowed.</summary>
public sealed class AccessOptions
{
    public string? RequiredClaimType { get; set; }
    public string? RequiredClaimValue { get; set; }
}

public interface IAccessPolicy
{
    bool IsAllowed(ClaimsPrincipal caller);
}

public sealed class ClaimsAccessPolicy : IAccessPolicy
{
    private readonly AccessOptions _options;

    public ClaimsAccessPolicy(AccessOptions options) => _options = options;

    public bool IsAllowed(ClaimsPrincipal caller) =>
        string.IsNullOrEmpty(_options.RequiredClaimType)
        || (caller.Identity?.IsAuthenticated == true
            && caller.HasClaim(c => c.Type == _options.RequiredClaimType
                && (_options.RequiredClaimValue is null || c.Value == _options.RequiredClaimValue)));
}

/// <summary>Records operation names, outcomes and durations. Never payloads.</summary>
internal static class Telemetry
{
    public static async Task<OperationResult<T>> Record<T>(ILogger logger, string operation, Func<Task<OperationResult<T>>> run)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var outcome = "Error";
        try
        {
            var result = await run().ConfigureAwait(false);
            outcome = result.Status.ToString();
            return result;
        }
        catch (OperationCanceledException)
        {
            outcome = "Cancelled";
            throw;
        }
        finally
        {
            logger.LogInformation("Operation {Operation} {Outcome} in {DurationMs} ms", operation, outcome, clock.ElapsedMilliseconds);
        }
    }

    public static OperationResult<T> Denied<T>() =>
        OperationResult<T>.Failure(OperationStatus.Denied, "Access", "The caller does not hold the required claim.");
}

/// <summary>The configuration operations shared by the CLI and the API.</summary>
public sealed class ConfigurationService
{
    private readonly IConfigurationProvider _provider;
    private readonly IAccessPolicy _access;
    private readonly ILogger<ConfigurationService> _logger;

    public ConfigurationService(IConfigurationProvider provider, IAccessPolicy access, ILogger<ConfigurationService> logger)
    {
        _provider = provider;
        _access = access;
        _logger = logger;
    }

    public Task<OperationResult<Configuration>> LoadAsync(ClaimsPrincipal caller, CancellationToken cancellationToken = default) =>
        Run("config.load", caller, async () =>
        {
            var configuration = await _provider.LoadAsync(cancellationToken).ConfigureAwait(false);
            if (configuration is null)
            {
                return OperationResult<Configuration>.Failure(OperationStatus.NotFound, "Configuration", "No configuration has been saved.");
            }

            var errors = configuration.Validate();
            return errors.Count == 0
                ? OperationResult<Configuration>.Success(configuration)
                : OperationResult<Configuration>.Failure(OperationStatus.Invalid, errors);
        });

    public Task<OperationResult<Configuration>> SaveAsync(
        Configuration configuration, ClaimsPrincipal caller, CancellationToken cancellationToken = default) =>
        Run("config.save", caller, async () =>
        {
            var errors = configuration.Validate();
            if (errors.Count > 0)
            {
                return OperationResult<Configuration>.Failure(OperationStatus.Invalid, errors);
            }

            await _provider.SaveAsync(configuration, cancellationToken).ConfigureAwait(false);
            return OperationResult<Configuration>.Success(configuration);
        });

    public Task<OperationResult<bool>> DeleteAsync(ClaimsPrincipal caller, CancellationToken cancellationToken = default) =>
        Run("config.delete", caller, async () =>
            await _provider.DeleteAsync(cancellationToken).ConfigureAwait(false)
                ? OperationResult<bool>.Success(true)
                : OperationResult<bool>.Failure(OperationStatus.NotFound, "Configuration", "No configuration has been saved."));

    private Task<OperationResult<T>> Run<T>(string operation, ClaimsPrincipal caller, Func<Task<OperationResult<T>>> run) =>
        Telemetry.Record(_logger, operation, async () =>
        {
            if (!_access.IsAllowed(caller))
            {
                return Telemetry.Denied<T>();
            }

            try
            {
                return await run().ConfigureAwait(false);
            }
            catch (ConfigurationStoreException ex)
            {
                return OperationResult<T>.Failure(OperationStatus.Failed, "Configuration", ex.Message);
            }
        });
}

/// <summary>Toolchain and assessment dispatch shared by the CLI and the API. Implementations arrive with 201 and 202.</summary>
public sealed class AssessmentService
{
    private readonly ConfigurationService _configurations;
    private readonly IAccessPolicy _access;
    private readonly ILogger<AssessmentService> _logger;
    private readonly IToolchainVerifier? _verifier;
    private readonly IAssessmentCoordinator? _coordinator;

    public AssessmentService(
        ConfigurationService configurations, IAccessPolicy access, ILogger<AssessmentService> logger,
        IToolchainVerifier? verifier = null, IAssessmentCoordinator? coordinator = null)
    {
        _configurations = configurations;
        _access = access;
        _logger = logger;
        _verifier = verifier;
        _coordinator = coordinator;
    }

    public Task<OperationResult<IReadOnlyList<ToolReadiness>>> VerifyToolchainAsync(
        ClaimsPrincipal caller, IProgress<ToolReadiness>? progress = null, CancellationToken cancellationToken = default) =>
        Dispatch("toolchain.verify", "Toolchain verification", _verifier, caller,
            (verifier, configuration) => verifier.VerifyAsync(configuration, progress, cancellationToken), cancellationToken);

    public Task<OperationResult<AssessmentProgress>> RunAsync(
        ClaimsPrincipal caller, bool authorisationAcknowledged,
        IProgress<AssessmentProgress>? progress = null, CancellationToken cancellationToken = default) =>
        authorisationAcknowledged
            ? Dispatch("assessment.run", "Assessment execution", _coordinator, caller,
                (coordinator, configuration) => coordinator.RunAsync(configuration, progress, cancellationToken), cancellationToken)
            : Task.FromResult(OperationResult<AssessmentProgress>.Failure(
                OperationStatus.Invalid, "Authorisation", "Confirm that you are authorised to assess this scope."));

    private Task<OperationResult<T>> Dispatch<TService, T>(
        string operation, string description, TService? service, ClaimsPrincipal caller,
        Func<TService, Configuration, Task<T>> call, CancellationToken cancellationToken)
        where TService : class =>
        Telemetry.Record(_logger, operation, async () =>
        {
            if (!_access.IsAllowed(caller))
            {
                return Telemetry.Denied<T>();
            }

            var loaded = await _configurations.LoadAsync(caller, cancellationToken).ConfigureAwait(false);
            if (!loaded.Succeeded)
            {
                return OperationResult<T>.Failure(loaded.Status, loaded.Errors);
            }

            return service is null
                ? OperationResult<T>.Failure(OperationStatus.Unavailable, "Operation", $"{description} is not available in this build.")
                : OperationResult<T>.Success(await call(service, loaded.Value!).ConfigureAwait(false));
        });
}
