namespace KampConnect.Camp.Business.Contracts.Requests;

/// <summary>POST /api/camps/{campId}/activities (zonder GroupId = hele kamp)</summary>
public record ActivityCreate(string Title, string? Description, Guid? GroupId, DateTime StartsAt, DateTime EndsAt);

/// <summary>PUT /api/camps/{campId}/activities/{activityId}</summary>
public record ActivityUpdate(string Title, string? Description, Guid? GroupId, DateTime StartsAt, DateTime EndsAt);
