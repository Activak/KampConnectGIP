namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>Een kind is uit een kamp gehaald (camp.ParticipantRemoved.v1).</summary>
public record ParticipantRemoved
{
    public Guid ParticipantId { get; init; }

    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    public Guid? GroupId { get; init; }

    public Guid ChildUserId { get; init; }
}
