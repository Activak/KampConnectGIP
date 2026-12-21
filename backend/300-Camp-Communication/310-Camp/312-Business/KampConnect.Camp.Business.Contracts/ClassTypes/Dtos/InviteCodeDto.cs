namespace KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

// IsActive wordt berekend: niet ingetrokken, niet vervallen en het maximum niet bereikt
public record InviteCodeDto(
    Guid InviteCodeId,
    Guid CampId,
    InviteCodePurpose Purpose,
    string Code,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    int? MaxUses,
    int UseCount,
    DateTime? RevokedAt,
    bool IsActive);
