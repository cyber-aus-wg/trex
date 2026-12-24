namespace CyberAus.Trex;

/// <summary>
/// Represents attestations, waivers, plans of action and milestones.
/// </summary>
public class HdfAmendments : HdfDocument
{
    /// <summary>
    /// The amendments name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The amendments description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The attestations.
    /// </summary>
    public List<HdfAttestation> Attestations { get; set; } = new();

    /// <summary>
    /// The waivers.
    /// </summary>
    public List<HdfWaiver> Waivers { get; set; } = new();

    /// <summary>
    /// The plans of action.
    /// </summary>
    public List<HdfPlanOfAction> PlansOfAction { get; set; } = new();

    /// <summary>
    /// The milestones.
    /// </summary>
    public List<HdfMilestone> Milestones { get; set; } = new();
}

/// <summary>
/// Represents an attestation.
/// </summary>
public class HdfAttestation
{
    /// <summary>
    /// The attestation identifier.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The attestation type.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The attestation description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The attestation date.
    /// </summary>
    public DateTimeOffset Date { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Represents a waiver.
/// </summary>
public class HdfWaiver
{
    /// <summary>
    /// The waiver identifier.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The waiver type.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The waiver description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The waiver date.
    /// </summary>
    public DateTimeOffset Date { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Represents a plan of action.
/// </summary>
public class HdfPlanOfAction
{
    /// <summary>
    /// The plan of action identifier.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The plan of action title.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The plan of action description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The milestones.
    /// </summary>
    public List<HdfMilestone> Milestones { get; set; } = new();
}

/// <summary>
/// Represents a milestone.
/// </summary>
public class HdfMilestone
{
    /// <summary>
    /// The milestone identifier.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// The milestone title.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The milestone description.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The milestone date.
    /// </summary>
    public DateTimeOffset Date { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// The milestone status.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}
