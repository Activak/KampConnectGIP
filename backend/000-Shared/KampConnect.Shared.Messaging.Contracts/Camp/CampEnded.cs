namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>Een kamp is voorbij (status passed) (camp.CampEnded.v1).</summary>
public record CampEnded
{
    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    public DateTime EndedAt { get; init; }
}
