using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CyberAus.Trex;

/// <summary>
/// Serialises and deserialises HDF documents.
/// </summary>
public static class HdfSerializer
{
    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Serialises an HDF document to JSON.
    /// </summary>
    public static string Serialize(HdfDocument document)
    {
        if (document == null)
            throw new ArgumentNullException(nameof(document));

        return JsonSerializer.Serialize(document, _options);
    }

    /// <summary>
    /// Deserialises an HDF system from JSON.
    /// </summary>
    public static HdfSystem DeserializeSystem(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentNullException(nameof(json));

        return JsonSerializer.Deserialize<HdfSystem>(json, _options)
            ?? throw new InvalidOperationException("Failed to deserialize HDF system");
    }

    /// <summary>
    /// Deserialises an HDF baseline from JSON.
    /// </summary>
    public static HdfBaseline DeserializeBaseline(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentNullException(nameof(json));

        return JsonSerializer.Deserialize<HdfBaseline>(json, _options)
            ?? throw new InvalidOperationException("Failed to deserialize HDF baseline");
    }

    /// <summary>
    /// Deserialises an HDF plan from JSON.
    /// </summary>
    public static HdfPlan DeserializePlan(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentNullException(nameof(json));

        return JsonSerializer.Deserialize<HdfPlan>(json, _options)
            ?? throw new InvalidOperationException("Failed to deserialize HDF plan");
    }

    /// <summary>
    /// Deserialises an HDF results document from JSON.
    /// </summary>
    public static HdfResults DeserializeResults(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentNullException(nameof(json));

        return JsonSerializer.Deserialize<HdfResults>(json, _options)
            ?? throw new InvalidOperationException("Failed to deserialize HDF results");
    }

    /// <summary>
    /// Deserialises an HDF amendments document from JSON.
    /// </summary>
    public static HdfAmendments DeserializeAmendments(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentNullException(nameof(json));

        return JsonSerializer.Deserialize<HdfAmendments>(json, _options)
            ?? throw new InvalidOperationException("Failed to deserialize HDF amendments");
    }

    /// <summary>
    /// Deserialises an HDF evidence package from JSON.
    /// </summary>
    public static HdfEvidencePackage DeserializeEvidencePackage(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentNullException(nameof(json));

        return JsonSerializer.Deserialize<HdfEvidencePackage>(json, _options)
            ?? throw new InvalidOperationException("Failed to deserialize HDF evidence package");
    }

    /// <summary>
    /// Deserialises an HDF comparison from JSON.
    /// </summary>
    public static HdfComparison DeserializeComparison(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentNullException(nameof(json));

        return JsonSerializer.Deserialize<HdfComparison>(json, _options)
            ?? throw new InvalidOperationException("Failed to deserialize HDF comparison");
    }

    /// <summary>
    /// Deserialises an HDF requirement change event from JSON.
    /// </summary>
    public static HdfRequirementChangeEvent DeserializeRequirementChangeEvent(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentNullException(nameof(json));

        return JsonSerializer.Deserialize<HdfRequirementChangeEvent>(json, _options)
            ?? throw new InvalidOperationException("Failed to deserialize HDF requirement change event");
    }

    /// <summary>
    /// Serialises an HDF system to JSON.
    /// </summary>
    public static string SerializeSystem(HdfSystem system)
    {
        return Serialize(system);
    }

    /// <summary>
    /// Serialises an HDF baseline to JSON.
    /// </summary>
    public static string SerializeBaseline(HdfBaseline baseline)
    {
        return Serialize(baseline);
    }

    /// <summary>
    /// Serialises an HDF plan to JSON.
    /// </summary>
    public static string SerializePlan(HdfPlan plan)
    {
        return Serialize(plan);
    }

    /// <summary>
    /// Serialises an HDF results document to JSON.
    /// </summary>
    public static string SerializeResults(HdfResults results)
    {
        return Serialize(results);
    }

    /// <summary>
    /// Serialises an HDF amendments document to JSON.
    /// </summary>
    public static string SerializeAmendments(HdfAmendments amendments)
    {
        return Serialize(amendments);
    }

    /// <summary>
    /// Serialises an HDF evidence package to JSON.
    /// </summary>
    public static string SerializeEvidencePackage(HdfEvidencePackage package)
    {
        return Serialize(package);
    }

    /// <summary>
    /// Serialises an HDF comparison to JSON.
    /// </summary>
    public static string SerializeComparison(HdfComparison comparison)
    {
        return Serialize(comparison);
    }

    /// <summary>
    /// Serialises an HDF requirement change event to JSON.
    /// </summary>
    public static string SerializeRequirementChangeEvent(HdfRequirementChangeEvent changeEvent)
    {
        return Serialize(changeEvent);
    }
}
