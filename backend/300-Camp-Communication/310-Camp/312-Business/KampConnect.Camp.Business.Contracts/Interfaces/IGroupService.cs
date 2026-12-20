using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;

namespace KampConnect.Camp.Business.Contracts.Interfaces;

public interface IGroupService
{
    public Task<GroupResult> GetGroupsAsync(CampUserContext user, Guid campId, CancellationToken ct = default);

    public Task<GroupResult> CreateGroupAsync(CampUserContext user, Guid campId, GroupCreate request, CancellationToken ct = default);

    public Task<GroupResult> UpdateGroupAsync(CampUserContext user, Guid campId, Guid groupId, GroupUpdate request, CancellationToken ct = default);

    // Enkel als er geen actieve deelnemers meer in zitten
    public Task<GroupResult> DeleteGroupAsync(CampUserContext user, Guid campId, Guid groupId, CancellationToken ct = default);
}
