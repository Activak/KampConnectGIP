using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Helpers;
using KampConnect.Camp.Business.Logic.Mapping;
using KampConnect.Camp.Data.Entity.Staff;
using KampConnect.Camp.Data.Interface.Repository;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace KampConnect.Camp.Business.Logic.Implementation;

public class StaffAssignmentService(
    ICampRepository campRepository,
    IGroupRepository groupRepository,
    IStaffAssignmentRepository staffAssignmentRepository,
    IUserSnapshotRepository userSnapshotRepository,
    IPublishEndpoint publishEndpoint,
    TimeProvider timeProvider,
    ILogger<StaffAssignmentService> logger) : IStaffAssignmentService
{
    #region GetStaffAsync
    public async Task<StaffAssignmentResult> GetStaffAsync(CampUserContext user, Guid campId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: false, ct);
        if (camp is null)
        {
            return StaffAssignmentResult.Fail(error);
        }

        var assignments = await staffAssignmentRepository.GetActiveAssignmentsByCampIdAsync(campId, ct);

        var names = await userSnapshotRepository.GetDisplayNamesAsync(assignments.Select(a => a.staff_user_id), ct);

        return StaffAssignmentResult.Ok(assignments: assignments
            .Select(a => a.ToDto(names.GetValueOrDefault(a.staff_user_id)))
            .ToList());
    }
    #endregion

    #region AssignStaffAsync
    public async Task<StaffAssignmentResult> AssignStaffAsync(CampUserContext user, Guid campId, StaffAssignmentCreate request, CancellationToken ct = default)
    {
        var validator = new CampValidator()
            .RequiredId("StaffUserId", request.StaffUserId)
            .Required("StaffRole", request.StaffRole);

        if (!validator.IsValid) return StaffAssignmentResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return StaffAssignmentResult.Fail(error);
        }

        // Zonder groep geldt de toewijzing voor het hele kamp
        if (request.GroupId is not null && await groupRepository.GetGroupByIdAsync(campId, request.GroupId.Value, ct) is null)
        {
            return StaffAssignmentResult.Fail(CampError.GroupNotFound);
        }

        if (await staffAssignmentRepository.HasActiveAssignmentAsync(campId, request.StaffUserId, request.GroupId, ct))
        {
            return StaffAssignmentResult.Fail(CampError.AlreadyAssigned);
        }

        var assignment = new StaffAssignment
        {
            staff_assignment_id = Guid.NewGuid(),
            camp_id = campId,
            group_id = request.GroupId,
            staff_user_id = request.StaffUserId,
            staff_role = request.StaffRole!.Value.ToEntity(),
            assigned_at = timeProvider.GetUtcNow().UtcDateTime
        };

        staffAssignmentRepository.Add(assignment);
        await staffAssignmentRepository.SaveChangesAsync(ct);

        await publishEndpoint.Publish(new StaffAssigned
        {
            StaffAssignmentId = assignment.staff_assignment_id,
            CampId = campId,
            TenantId = camp.tenant_id,
            GroupId = assignment.group_id,
            StaffUserId = assignment.staff_user_id,
            StaffRole = assignment.staff_role.ToString()
        }, ct);

        logger.LogInformation("Staff {StaffUserId} assigned to camp {CampId} as {StaffRole}", assignment.staff_user_id, campId, assignment.staff_role);

        var names = await userSnapshotRepository.GetDisplayNamesAsync([assignment.staff_user_id], ct);

        return StaffAssignmentResult.Ok(assignment: assignment.ToDto(names.GetValueOrDefault(assignment.staff_user_id)));
    }
    #endregion

    #region RevokeStaffAsync
    public async Task<StaffAssignmentResult> RevokeStaffAsync(CampUserContext user, Guid campId, Guid staffAssignmentId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return StaffAssignmentResult.Fail(error);
        }

        var assignment = await staffAssignmentRepository.GetAssignmentByIdAsync(campId, staffAssignmentId, ct);
        if (assignment is null || assignment.revoked_at is not null)
        {
            return StaffAssignmentResult.Fail(CampError.StaffAssignmentNotFound);
        }

        // Intrekken in plaats van verwijderen: de geschiedenis blijft bewaard
        assignment.revoked_at = timeProvider.GetUtcNow().UtcDateTime;
        await staffAssignmentRepository.SaveChangesAsync(ct);

        await publishEndpoint.Publish(new StaffRevoked
        {
            StaffAssignmentId = assignment.staff_assignment_id,
            CampId = campId,
            TenantId = camp.tenant_id,
            GroupId = assignment.group_id,
            StaffUserId = assignment.staff_user_id
        }, ct);

        logger.LogInformation("Staff assignment {StaffAssignmentId} revoked in camp {CampId}", staffAssignmentId, campId);

        return StaffAssignmentResult.Ok();
    }
    #endregion
}
