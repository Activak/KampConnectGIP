namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>Een kind is naar een andere groep verplaatst; chat- en belrechten schuiven mee.</summary>
public record ParticipantMoved
{
    public Guid ParticipantId { get; init; }

    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    public Guid ChildUserId { get; init; }

    public Guid? FromGroupId { get; init; }

    public Guid ToGroupId { get; init; }
}
