using System.Text.Json;
using Corvus.Text.Json;
using CyberAus.Trex.Hdf.Validators.AmendmentsSchema;
using CyberAus.Trex.Hdf.Validators.BaselineSchema;
using CyberAus.Trex.Hdf.Validators.ComparisonSchema;
using CyberAus.Trex.Hdf.Validators.EvidencePackageSchema;
using CyberAus.Trex.Hdf.Validators.PlanSchema;
using CyberAus.Trex.Hdf.Validators.RequirementChangeEventSchema;
using CyberAus.Trex.Hdf.Validators.ResultsSchema;
using CyberAus.Trex.Hdf.Validators.SystemSchema;
using CorvusElement = Corvus.Text.Json.JsonElement;

namespace CyberAus.Trex.Hdf;

/// <summary>Validates JSON against the HDF 3.9.0 schema for one document family.</summary>
public static class HdfValidator
{
    public static HdfValidationResult Validate(HdfDocumentType type, string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Failure("Document is empty.");
        }

        try
        {
            using var document = ParsedJsonDocument<CorvusElement>.Parse(json);

            // Fast path: collect diagnostics only when the document is invalid.
            if (Evaluate(type, document.RootElement, null))
            {
                return new HdfValidationResult(Array.Empty<HdfValidationError>());
            }

            using var collector = JsonSchemaResultsCollector.Create(JsonSchemaResultsLevel.Basic);
            Evaluate(type, document.RootElement, collector);
            var errors = new List<HdfValidationError>();
            foreach (var result in collector.EnumerateResults())
            {
                if (!result.IsMatch)
                {
                    errors.Add(new HdfValidationError(
                        result.GetDocumentEvaluationLocationText(),
                        result.GetMessageText()));
                }
            }

            return errors.Count > 0 ? new HdfValidationResult(errors) : Failure("Document does not match the schema.");
        }
        catch (Corvus.Text.Json.JsonException ex)
        {
            // The parser message can quote document content, so report the position only.
            return Failure($"Malformed JSON at line {ex.LineNumber}, byte {ex.BytePositionInLine}.");
        }
    }

    private static HdfValidationResult Failure(string message) =>
        new(new[] { new HdfValidationError(string.Empty, message) });

    private static bool Evaluate(HdfDocumentType type, in CorvusElement element, IJsonSchemaResultsCollector? collector) =>
        type switch
        {
            HdfDocumentType.Results => HdfResultsEvaluator.Evaluate(element, collector),
            HdfDocumentType.Baseline => HdfBaselineEvaluator.Evaluate(element, collector),
            HdfDocumentType.System => HdfSystemEvaluator.Evaluate(element, collector),
            HdfDocumentType.Plan => HdfPlanEvaluator.Evaluate(element, collector),
            HdfDocumentType.Amendments => HdfAmendmentsEvaluator.Evaluate(element, collector),
            HdfDocumentType.EvidencePackage => HdfEvidencePackageEvaluator.Evaluate(element, collector),
            HdfDocumentType.Comparison => HdfComparisonEvaluator.Evaluate(element, collector),
            HdfDocumentType.RequirementChangeEvent => HdfRequirementChangeEventEvaluator.Evaluate(element, collector),
            _ => throw new ArgumentOutOfRangeException(nameof(type)),
        };
}

/// <summary>Loads and emits HDF documents. Both directions are schema-validated.</summary>
public static class HdfSerializer
{
    public static T Load<T>(string json) where T : class
    {
        var type = TypeOf<T>();
        Require(type, json);
        return System.Text.Json.JsonSerializer.Deserialize<T>(json, Converter.Settings)
            ?? throw new HdfValidationException(type, new[] { new HdfValidationError(string.Empty, "Document is null.") });
    }

    public static string Serialize<T>(T document) where T : class
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        var type = TypeOf<T>();
        var json = System.Text.Json.JsonSerializer.Serialize(document, Converter.Settings);
        Require(type, json);
        return json;
    }

    private static void Require(HdfDocumentType type, string json)
    {
        var result = HdfValidator.Validate(type, json);
        if (!result.IsValid)
        {
            throw new HdfValidationException(type, result.Errors);
        }
    }

    private static HdfDocumentType TypeOf<T>() =>
        typeof(T).Namespace == typeof(HdfResults).Namespace
        && Enum.TryParse<HdfDocumentType>(typeof(T).Name.Substring("Hdf".Length), out var type)
            ? type
            : throw new NotSupportedException($"{typeof(T).Name} is not an HDF document type.");
}
