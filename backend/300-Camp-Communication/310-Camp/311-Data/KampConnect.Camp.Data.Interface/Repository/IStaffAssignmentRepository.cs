using KampConnect.Camp.Data.Entity.Staff;

namespace KampConnect.Camp.Data.Interface.Repository;

public interface IStaffAssignmentRepository
{
    // Toewijzingen die niet ingetrokken zijn
    public Task<List<StaffAssignment>> GetActiveAssignmentsByCampIdAsync(Guid campId, CancellationToken ct = default);

    public Task<StaffAssignment?> GetAssignmentByIdAsync(Guid campId, Guid staffAssignmentId, CancellationToken ct = default);

    // Is deze persoon al actief toegewezen aan dit kamp/deze groep?
    public Task<bool> HasActiveAssignmentAsync(Guid campId, Guid staffUserId, Guid? groupId, CancellationToken ct = default);

    public void Add(StaffAssignment assignment);

    public Task SaveChangesAsync(CancellationToken ct = default);
}
