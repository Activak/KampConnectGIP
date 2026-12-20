using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Camp.Business.Contracts.ClassTypes.Results;

public record StaffAssignmentResult(
    bool Succeeded,
    CampError Error = CampError.None,
    StaffAssignmentDto? Assignment = null,
    List<StaffAssignmentDto>? Assignments = null,
    IDictionary<string, string[]>? ValidationErrors = null) : ICampResult
{
    public static StaffAssignmentResult Ok(StaffAssignmentDto? assignment = null, List<StaffAssignmentDto>? assignments = null) => new(true, Assignment: assignment, Assignments: assignments);
    public static StaffAssignmentResult Fail(CampError error) => new(false, error);
    public static StaffAssignmentResult Invalid(IDictionary<string, string[]> errors) => new(false, CampError.ValidationFailed, ValidationErrors: errors);
}
