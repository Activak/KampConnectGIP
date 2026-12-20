using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Camp.Business.Contracts.ClassTypes.Results;

public record ActivityResult(
    bool Succeeded,
    CampError Error = CampError.None,
    ActivityDto? Activity = null,
    List<ActivityDto>? Activities = null,
    IDictionary<string, string[]>? ValidationErrors = null) : ICampResult
{
    public static ActivityResult Ok(ActivityDto? activity = null, List<ActivityDto>? activities = null) => new(true, Activity: activity, Activities: activities);
    public static ActivityResult Fail(CampError error) => new(false, error);
    public static ActivityResult Invalid(IDictionary<string, string[]> errors) => new(false, CampError.ValidationFailed, ValidationErrors: errors);
}
