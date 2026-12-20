namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>Leiding is toegewezen aan een kamp of groep (camp.StaffAssigned.v1).</summary>
public record StaffAssigned
{
    public Guid StaffAssignmentId { get; init; }

    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    /// <summary>Leeg = toewijzing voor het hele kamp.</summary>
    public Guid? GroupId { get; init; }

    public Guid StaffUserId { get; init; }

    /// <summary>camp_leader of animator.</summary>
    public string StaffRole { get; init; } = string.Empty;
}
