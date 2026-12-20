using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Camp.Data.Entity.Staff;

namespace KampConnect.Camp.Business.Logic.Mapping;

using EntityStaffRole = KampConnect.Camp.Data.Entity.Staff.StaffRole;
using StaffRole = KampConnect.Camp.Business.Contracts.ClassTypes.StaffRole;

internal static class StaffAssignmentMapper
{
    public static StaffAssignmentDto ToDto(this StaffAssignment assignment, string? displayName)
    {
        return new StaffAssignmentDto(StaffAssignmentId: assignment.staff_assignment_id,
                                      StaffUserId: assignment.staff_user_id,
                                      DisplayName: displayName,
                                      GroupId: assignment.group_id,
                                      StaffRole: assignment.staff_role.ToContract(),
                                      AssignedAt: assignment.assigned_at);
    }

    public static StaffRole ToContract(this EntityStaffRole role)
    {
        return role switch
        {
            EntityStaffRole.camp_leader => StaffRole.CampLeader,
            EntityStaffRole.animator => StaffRole.Animator,
            _ => throw new InvalidOperationException($"Invalid staff role: {role}")
        };
    }

    public static EntityStaffRole ToEntity(this StaffRole role)
    {
        return role switch
        {
            StaffRole.CampLeader => EntityStaffRole.camp_leader,
            StaffRole.Animator => EntityStaffRole.animator,
            _ => throw new InvalidOperationException($"Invalid staff role: {role}")
        };
    }
}
