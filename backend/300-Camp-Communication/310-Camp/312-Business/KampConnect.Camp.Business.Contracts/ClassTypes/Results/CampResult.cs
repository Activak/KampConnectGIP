using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Camp.Business.Contracts.ClassTypes.Results;

public enum CampError
{
    None = 0,
    ValidationFailed = 1,
    CampNotFound = 2,
    GroupNotFound = 3,
    ParticipantNotFound = 4,
    StaffAssignmentNotFound = 5,
    ActivityNotFound = 6,
    NotAuthorized = 7,
    AlreadyPublished = 8,
    InvalidStatusTransition = 9,
    GroupHasActiveParticipants = 10,
    AlreadyParticipant = 11,
    AlreadyAssigned = 12,
    InviteCodeNotFound = 13,
    CampClosed = 14,
    InvalidInviteCode = 15,
    InviteCodeUsedUp = 16,
    AlreadyRequested = 17,
    JoinRequestNotFound = 18,
    JoinRequestAlreadyDecided = 19
}

// Gemeenschappelijk voor alle results, zodat de controllers fouten op één plek vertalen
public interface ICampResult
{
    bool Succeeded { get; }
    CampError Error { get; }
    IDictionary<string, string[]>? ValidationErrors { get; }
}

public record CampResult(
    bool Succeeded,
    CampError Error = CampError.None,
    CampDto? Camp = null,
    PageDto<CampDto>? Camps = null,
    IDictionary<string, string[]>? ValidationErrors = null) : ICampResult
{
    public static CampResult Ok(CampDto? camp = null, PageDto<CampDto>? camps = null) => new(true, Camp: camp, Camps: camps);
    public static CampResult Fail(CampError error) => new(false, error);
    public static CampResult Invalid(IDictionary<string, string[]> errors) => new(false, CampError.ValidationFailed, ValidationErrors: errors);
}
