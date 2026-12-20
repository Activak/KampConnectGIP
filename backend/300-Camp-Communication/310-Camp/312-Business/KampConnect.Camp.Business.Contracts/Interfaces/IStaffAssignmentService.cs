using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;

namespace KampConnect.Camp.Business.Contracts.Interfaces;

public interface IStaffAssignmentService
{
    public Task<StaffAssignmentResult> GetStaffAsync(CampUserContext user, Guid campId, CancellationToken ct = default);

    public Task<StaffAssignmentResult> AssignStaffAsync(CampUserContext user, Guid campId, StaffAssignmentCreate request, CancellationToken ct = default);

    public Task<StaffAssignmentResult> RevokeStaffAsync(CampUserContext user, Guid campId, Guid staffAssignmentId, CancellationToken ct = default);
}
