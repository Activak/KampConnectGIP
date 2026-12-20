namespace KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

public record StaffAssignmentDto(
    Guid StaffAssignmentId,
    Guid StaffUserId,
    string? DisplayName,
    Guid? GroupId,
    StaffRole StaffRole,
    DateTime AssignedAt);
