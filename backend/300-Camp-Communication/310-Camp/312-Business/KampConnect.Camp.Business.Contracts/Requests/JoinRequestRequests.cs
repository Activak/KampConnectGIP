namespace KampConnect.Camp.Business.Contracts.Requests;

/// <summary>
/// POST /api/join/{code}: een ouder vraagt om een kind in te schrijven.
/// ChildUserId komt uit het gezin van de ouder in de User-service; de naam ziet de leiding bij het goedkeuren.
/// </summary>
public record JoinRequestCreate(Guid ChildUserId, string ChildFirstName, string ChildLastName, DateOnly? ChildBirthDate);

/// <summary>POST /api/camps/{campId}/join-requests/{joinRequestId}/approve</summary>
public record JoinRequestApprove(Guid GroupId);
