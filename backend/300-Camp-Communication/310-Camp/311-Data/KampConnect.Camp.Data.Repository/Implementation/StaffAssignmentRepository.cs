using KampConnect.Camp.Data.Context.Implementation;
using KampConnect.Camp.Data.Entity.Staff;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Camp.Data.Repository.Implementation;

public class StaffAssignmentRepository(KampConnectCampDbContext dbContext) : IStaffAssignmentRepository
{
    public Task<List<StaffAssignment>> GetActiveAssignmentsByCampIdAsync(Guid campId, CancellationToken ct = default) =>
        dbContext.StaffAssignments
            .AsNoTracking()
            .Where(s => s.camp_id == campId && s.revoked_at == null)
            .OrderBy(s => s.assigned_at)
            .ToListAsync(ct);

    public Task<StaffAssignment?> GetAssignmentByIdAsync(Guid campId, Guid staffAssignmentId, CancellationToken ct = default) =>
        dbContext.StaffAssignments.FirstOrDefaultAsync(s => s.camp_id == campId && s.staff_assignment_id == staffAssignmentId, ct);

    public Task<bool> HasActiveAssignmentAsync(Guid campId, Guid staffUserId, Guid? groupId, CancellationToken ct = default) =>
        dbContext.StaffAssignments.AnyAsync(s =>
            s.camp_id == campId &&
            s.staff_user_id == staffUserId &&
            s.group_id == groupId &&
            s.revoked_at == null, ct);

    public void Add(StaffAssignment assignment) => dbContext.StaffAssignments.Add(assignment);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
