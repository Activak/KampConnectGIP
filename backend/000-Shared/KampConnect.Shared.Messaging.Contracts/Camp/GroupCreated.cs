namespace KampConnect.Shared.Messaging.Contracts.Camp;

/// <summary>Een groep is toegevoegd aan een kamp; Messaging maakt hiervoor een groepschat aan.</summary>
public record GroupCreated
{
    public Guid GroupId { get; init; }

    public Guid CampId { get; init; }

    public int TenantId { get; init; }

    public string Name { get; init; } = string.Empty;
}
