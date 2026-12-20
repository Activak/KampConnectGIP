namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>Een kind is toegevoegd aan een kamp (camp.ParticipantAdded.v1).</summary>
public record ParticipantAdded
{
    public Guid ParticipantId { get; init; }

    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    public Guid? GroupId { get; init; }

    public Guid ChildUserId { get; init; }
}
