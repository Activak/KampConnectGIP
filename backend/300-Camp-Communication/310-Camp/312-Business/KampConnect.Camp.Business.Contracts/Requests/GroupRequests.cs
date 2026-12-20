namespace KampConnect.Camp.Business.Contracts.Requests;

/// <summary>POST /api/camps/{campId}/groups</summary>
public record GroupCreate(string Name, int? AgeMin, int? AgeMax);

/// <summary>PUT /api/camps/{campId}/groups/{groupId}</summary>
public record GroupUpdate(string Name, int? AgeMin, int? AgeMax);
