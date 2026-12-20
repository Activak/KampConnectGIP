namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>Een kamp is gepubliceerd (camp.CampPublished.v1).</summary>
public record CampPublished
{
    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    public DateTime PublishedAt { get; init; }
}
