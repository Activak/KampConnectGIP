namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>Een kamp is aangemaakt (camp.CampCreated.v1).</summary>
public record CampCreated
{
    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    public Guid CreatedByUserId { get; init; }

    public string Name { get; init; } = string.Empty;

    public DateOnly StartDate { get; init; }

    public DateOnly EndDate { get; init; }
}
