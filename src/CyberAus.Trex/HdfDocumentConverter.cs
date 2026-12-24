using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CyberAus.Trex;

/// <summary>
/// Custom JSON converter for HDF documents that handles polymorphic serialization.
/// </summary>
public class HdfDocumentConverter : JsonConverter<HdfDocument>
{
    public override HdfDocument? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Expected StartObject");

        var documentType = reader.GetString();
        if (string.IsNullOrEmpty(documentType))
            throw new JsonException("Missing 'type' property");

        return documentType switch
        {
            "HdfSystem" => ReadSystem(ref reader, options),
            "HdfBaseline" => ReadBaseline(ref reader, options),
            "HdfPlan" => ReadPlan(ref reader, options),
            "HdfResults" => ReadResults(ref reader, options),
            "HdfAmendments" => ReadAmendments(ref reader, options),
            "HdfEvidencePackage" => ReadEvidencePackage(ref reader, options),
            "HdfComparison" => ReadComparison(ref reader, options),
            "HdfRequirementChangeEvent" => ReadRequirementChangeEvent(ref reader, options),
            _ => throw new JsonException($"Unknown HDF document type: {documentType}")
        };
    }

    public override void Write(Utf8JsonWriter writer, HdfDocument value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("type", value.GetType().Name);
        writer.WriteEndObject();
    }

    private static HdfSystem ReadSystem(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        var system = JsonSerializer.Deserialize<HdfSystem>(root.GetRawText(), options)
            ?? throw new JsonException("Failed to deserialize HDF system");
        return system;
    }

    private static HdfBaseline ReadBaseline(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        var baseline = JsonSerializer.Deserialize<HdfBaseline>(root.GetRawText(), options)
            ?? throw new JsonException("Failed to deserialize HDF baseline");
        return baseline;
    }

    private static HdfPlan ReadPlan(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        var plan = JsonSerializer.Deserialize<HdfPlan>(root.GetRawText(), options)
            ?? throw new JsonException("Failed to deserialize HDF plan");
        return plan;
    }

    private static HdfResults ReadResults(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        var results = JsonSerializer.Deserialize<HdfResults>(root.GetRawText(), options)
            ?? throw new JsonException("Failed to deserialize HDF results");
        return results;
    }

    private static HdfAmendments ReadAmendments(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        var amendments = JsonSerializer.Deserialize<HdfAmendments>(root.GetRawText(), options)
            ?? throw new JsonException("Failed to deserialize HDF amendments");
        return amendments;
    }

    private static HdfEvidencePackage ReadEvidencePackage(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        var package = JsonSerializer.Deserialize<HdfEvidencePackage>(root.GetRawText(), options)
            ?? throw new JsonException("Failed to deserialize HDF evidence package");
        return package;
    }

    private static HdfComparison ReadComparison(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        var comparison = JsonSerializer.Deserialize<HdfComparison>(root.GetRawText(), options)
            ?? throw new JsonException("Failed to deserialize HDF comparison");
        return comparison;
    }

    private static HdfRequirementChangeEvent ReadRequirementChangeEvent(ref Utf8JsonReader reader, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;
        var changeEvent = JsonSerializer.Deserialize<HdfRequirementChangeEvent>(root.GetRawText(), options)
            ?? throw new JsonException("Failed to deserialize HDF requirement change event");
        return changeEvent;
    }
}
