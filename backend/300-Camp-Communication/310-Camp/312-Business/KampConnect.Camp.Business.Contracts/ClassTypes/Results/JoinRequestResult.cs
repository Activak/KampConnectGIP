using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Camp.Business.Contracts.ClassTypes.Results;

public record JoinRequestResult(
    bool Succeeded,
    CampError Error = CampError.None,
    InvitePreviewDto? Preview = null,
    JoinRequestDto? JoinRequest = null,
    List<JoinRequestDto>? JoinRequests = null,
    IDictionary<string, string[]>? ValidationErrors = null) : ICampResult
{
    public static JoinRequestResult Ok(InvitePreviewDto? preview = null, JoinRequestDto? joinRequest = null, List<JoinRequestDto>? joinRequests = null) =>
        new(true, Preview: preview, JoinRequest: joinRequest, JoinRequests: joinRequests);
    public static JoinRequestResult Fail(CampError error) => new(false, error);
    public static JoinRequestResult Invalid(IDictionary<string, string[]> errors) => new(false, CampError.ValidationFailed, ValidationErrors: errors);
}
