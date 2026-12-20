namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>Een toewijzing van leiding is ingetrokken.</summary>
public record StaffRevoked
{
    public Guid StaffAssignmentId { get; init; }

    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    public Guid? GroupId { get; init; }

    public Guid StaffUserId { get; init; }
}
