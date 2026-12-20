using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Camp.Business.Contracts.ClassTypes.Results;

public record ParticipantResult(
    bool Succeeded,
    CampError Error = CampError.None,
    ParticipantDto? Participant = null,
    List<ParticipantDto>? Participants = null,
    IDictionary<string, string[]>? ValidationErrors = null) : ICampResult
{
    public static ParticipantResult Ok(ParticipantDto? participant = null, List<ParticipantDto>? participants = null) => new(true, Participant: participant, Participants: participants);
    public static ParticipantResult Fail(CampError error) => new(false, error);
    public static ParticipantResult Invalid(IDictionary<string, string[]> errors) => new(false, CampError.ValidationFailed, ValidationErrors: errors);
}
