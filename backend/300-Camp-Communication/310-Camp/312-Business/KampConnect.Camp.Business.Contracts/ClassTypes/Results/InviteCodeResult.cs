using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Camp.Business.Contracts.ClassTypes.Results;

public record InviteCodeResult(
    bool Succeeded,
    CampError Error = CampError.None,
    InviteCodeDto? InviteCode = null,
    List<InviteCodeDto>? InviteCodes = null,
    IDictionary<string, string[]>? ValidationErrors = null) : ICampResult
{
    public static InviteCodeResult Ok(InviteCodeDto? inviteCode = null, List<InviteCodeDto>? inviteCodes = null) => new(true, InviteCode: inviteCode, InviteCodes: inviteCodes);
    public static InviteCodeResult Fail(CampError error) => new(false, error);
    public static InviteCodeResult Invalid(IDictionary<string, string[]> errors) => new(false, CampError.ValidationFailed, ValidationErrors: errors);
}
