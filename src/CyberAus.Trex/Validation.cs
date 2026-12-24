namespace CyberAus.Trex;

/// <summary>
/// Validates HDF documents.
/// </summary>
public static class HdfValidator
{
    /// <summary>
    /// Validates an HDF document.
    /// </summary>
    public static ValidationResult Validate(HdfDocument document)
    {
        var errors = new List<string>();

        if (document == null)
        {
            errors.Add("Document cannot be null");
            return new ValidationResult(errors);
        }

        if (string.IsNullOrWhiteSpace(document.Type))
        {
            errors.Add("Document type cannot be null or empty");
        }

        if (string.IsNullOrWhiteSpace(document.Id))
        {
            errors.Add("Document ID cannot be null or empty");
        }

        if (string.IsNullOrWhiteSpace(document.Source))
        {
            errors.Add("Document source cannot be null or empty");
        }

        if (string.IsNullOrWhiteSpace(document.Licence))
        {
            errors.Add("Document licence cannot be null or empty");
        }

        if (document.CreatedAt == default)
        {
            errors.Add("Document created at cannot be default");
        }

        if (document.ModifiedAt == default)
        {
            errors.Add("Document modified at cannot be default");
        }

        return new ValidationResult(errors);
    }

    /// <summary>
    /// Validates an HDF system.
    /// </summary>
    public static ValidationResult ValidateSystem(HdfSystem system)
    {
        var errors = new List<string>();

        if (system == null)
        {
            errors.Add("System cannot be null");
            return new ValidationResult(errors);
        }

        if (string.IsNullOrWhiteSpace(system.Name))
        {
            errors.Add("System name cannot be null or empty");
        }

        if (string.IsNullOrWhiteSpace(system.Description))
        {
            errors.Add("System description cannot be null or empty");
        }

        if (system.Components == null)
        {
            errors.Add("System components cannot be null");
        }

        if (system.Relationships == null)
        {
            errors.Add("System relationships cannot be null");
        }

        return new ValidationResult(errors);
    }

    /// <summary>
    /// Validates an HDF baseline.
    /// </summary>
    public static ValidationResult ValidateBaseline(HdfBaseline baseline)
    {
        var errors = new List<string>();

        if (baseline == null)
        {
            errors.Add("Baseline cannot be null");
            return new ValidationResult(errors);
        }

        if (string.IsNullOrWhiteSpace(baseline.Name))
        {
            errors.Add("Baseline name cannot be null or empty");
        }

        if (baseline.Requirements == null)
        {
            errors.Add("Baseline requirements cannot be null");
        }

        return new ValidationResult(errors);
    }

    /// <summary>
    /// Validates an HDF plan.
    /// </summary>
    public static ValidationResult ValidatePlan(HdfPlan plan)
    {
        var errors = new List<string>();

        if (plan == null)
        {
            errors.Add("Plan cannot be null");
            return new ValidationResult(errors);
        }

        if (string.IsNullOrWhiteSpace(plan.Name))
        {
            errors.Add("Plan name cannot be null or empty");
        }

        if (string.IsNullOrWhiteSpace(plan.Scope))
        {
            errors.Add("Plan scope cannot be null or empty");
        }

        return new ValidationResult(errors);
    }

    /// <summary>
    /// Validates an HDF results document.
    /// </summary>
    public static ValidationResult ValidateResults(HdfResults results)
    {
        var errors = new List<string>();

        if (results == null)
        {
            errors.Add("Results cannot be null");
            return new ValidationResult(errors);
        }

        if (string.IsNullOrWhiteSpace(results.Name))
        {
            errors.Add("Results name cannot be null or empty");
        }

        if (results.Results == null)
        {
            errors.Add("Results results cannot be null");
        }

        return new ValidationResult(errors);
    }

    /// <summary>
    /// Validates an HDF amendments document.
    /// </summary>
    public static ValidationResult ValidateAmendments(HdfAmendments amendments)
    {
        var errors = new List<string>();

        if (amendments == null)
        {
            errors.Add("Amendments cannot be null");
            return new ValidationResult(errors);
        }

        return new ValidationResult(errors);
    }

    /// <summary>
    /// Validates an HDF evidence package.
    /// </summary>
    public static ValidationResult ValidateEvidencePackage(HdfEvidencePackage package)
    {
        var errors = new List<string>();

        if (package == null)
        {
            errors.Add("Evidence package cannot be null");
            return new ValidationResult(errors);
        }

        return new ValidationResult(errors);
    }

    /// <summary>
    /// Validates an HDF comparison.
    /// </summary>
    public static ValidationResult ValidateComparison(HdfComparison comparison)
    {
        var errors = new List<string>();

        if (comparison == null)
        {
            errors.Add("Comparison cannot be null");
            return new ValidationResult(errors);
        }

        if (string.IsNullOrWhiteSpace(comparison.Name))
        {
            errors.Add("Comparison name cannot be null or empty");
        }

        return new ValidationResult(errors);
    }

    /// <summary>
    /// Validates an HDF requirement change event.
    /// </summary>
    public static ValidationResult ValidateRequirementChangeEvent(HdfRequirementChangeEvent changeEvent)
    {
        var errors = new List<string>();

        if (changeEvent == null)
        {
            errors.Add("Requirement change event cannot be null");
            return new ValidationResult(errors);
        }

        if (string.IsNullOrWhiteSpace(changeEvent.Name))
        {
            errors.Add("Requirement change event name cannot be null or empty");
        }

        return new ValidationResult(errors);
    }
}

/// <summary>
/// Represents the result of a validation.
/// </summary>
public class ValidationResult
{
    /// <summary>
    /// The validation errors.
    /// </summary>
    public List<string> Errors { get; }

    /// <summary>
    /// Whether the validation passed.
    /// </summary>
    public bool IsValid => Errors.Count == 0;

    public ValidationResult(List<string> errors)
    {
        Errors = errors ?? new List<string>();
    }
}
