namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>
/// De leiding keurde de aanvraag van een ouder goed (camp.GuardianApproved.v1).
/// Identity geeft de ouder daarop de rol guardian binnen de organisatie.
/// </summary>
public record GuardianApproved
{
    public Guid JoinRequestId { get; init; }

    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    /// <summary>Identity-id van de ouder (sub uit het token).</summary>
    public Guid GuardianUserId { get; init; }

    public Guid ParticipantId { get; init; }

    public Guid ChildUserId { get; init; }
}
