using KampConnect.Camp.Business.Contracts.ClassTypes;

namespace KampConnect.Camp.Business.Contracts.Requests;

/// <summary>POST /api/camps</summary>
public record CampCreate(string Name, string? Description, string? Location, DateOnly StartDate, DateOnly EndDate, int? AgeMin, int? AgeMax);

/// <summary>PUT /api/camps/{campId}</summary>
public record CampUpdate(string Name, string? Description, string? Location, DateOnly StartDate, DateOnly EndDate, int? AgeMin, int? AgeMax);

/// <summary>PUT /api/camps/{campId}/status</summary>
public record CampStatusUpdate(CampStatus? Status);
