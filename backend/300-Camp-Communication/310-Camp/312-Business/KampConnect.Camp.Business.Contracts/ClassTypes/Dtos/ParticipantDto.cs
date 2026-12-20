namespace KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

public record ParticipantDto(
    Guid ParticipantId,
    Guid ChildUserId,
    // Uit het read model (cmp_user_snapshot); leeg als de User-service hem nog niet doorgaf
    string? DisplayName,
    Guid? GroupId,
    DateTime JoinedAt,
    bool IsActive);
