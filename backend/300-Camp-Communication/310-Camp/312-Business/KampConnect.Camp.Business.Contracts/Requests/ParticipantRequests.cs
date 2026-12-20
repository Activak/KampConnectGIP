namespace KampConnect.Camp.Business.Contracts.Requests;

/// <summary>POST /api/camps/{campId}/participants</summary>
public record ParticipantCreate(Guid ChildUserId, Guid GroupId);

/// <summary>PATCH /api/camps/{campId}/participants/{participantId}</summary>
public record ParticipantMove(Guid GroupId);
