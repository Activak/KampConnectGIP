using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Camp.Business.Contracts.ClassTypes.Results;

public record GroupResult(
    bool Succeeded,
    CampError Error = CampError.None,
    GroupDto? Group = null,
    List<GroupDto>? Groups = null,
    IDictionary<string, string[]>? ValidationErrors = null) : ICampResult
{
    public static GroupResult Ok(GroupDto? group = null, List<GroupDto>? groups = null) => new(true, Group: group, Groups: groups);
    public static GroupResult Fail(CampError error) => new(false, error);
    public static GroupResult Invalid(IDictionary<string, string[]> errors) => new(false, CampError.ValidationFailed, ValidationErrors: errors);
}
