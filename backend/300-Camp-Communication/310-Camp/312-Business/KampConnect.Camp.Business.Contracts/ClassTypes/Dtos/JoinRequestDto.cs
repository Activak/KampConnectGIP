namespace KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

public record JoinRequestDto(
    Guid JoinRequestId,
    Guid CampId,
    Guid GuardianUserId,
    Guid ChildUserId,
    string ChildDisplayName,
    DateOnly? ChildBirthDate,
    JoinRequestStatus Status,
    DateTime RequestedAt,
    DateTime? DecidedAt,
    Guid? ParticipantId);
