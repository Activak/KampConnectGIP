using KampConnect.Camp.Data.Entity.Activities;
using KampConnect.Camp.Data.Entity.Camps;
using KampConnect.Camp.Data.Entity.Groups;
using KampConnect.Camp.Data.Entity.Participants;
using KampConnect.Camp.Data.Entity.Staff;
using KampConnect.Camp.Data.Interface.Repository;
using MassTransit;

namespace KampConnect.Camp.Tests.Fakes;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;

// Eenvoudige in-memory opslag gedeeld door de fake repositories
public class FakeStore
{
    public List<Camp> Camps { get; } = [];
    public List<CampStatusHistory> StatusHistory { get; } = [];
    public List<Group> Groups { get; } = [];
    public List<Participant> Participants { get; } = [];
    public List<ParticipantGuardianScope> GuardianScopes { get; } = [];
    public List<StaffAssignment> StaffAssignments { get; } = [];
    public List<Activity> Activities { get; } = [];
    public Dictionary<Guid, string> DisplayNames { get; } = [];
    public int SaveCount { get; set; }

    public Camp AddCamp(int tenantId = 1, CampStatus status = CampStatus.concept, bool isPublished = false)
    {
        var camp = new Camp
        {
            camp_id = Guid.NewGuid(),
            tenant_id = tenantId,
            name = "Zomerkamp",
            start_date = new DateOnly(2027, 7, 1),
            end_date = new DateOnly(2027, 7, 10),
            status = status,
            is_published = isPublished,
            created_at = DateTime.UtcNow
        };
        Camps.Add(camp);
        return camp;
    }

    public Group AddGroup(Camp camp, string name = "Kabouters")
    {
        var group = new Group { group_id = Guid.NewGuid(), camp_id = camp.camp_id, name = name, created_at = DateTime.UtcNow };
        Groups.Add(group);
        return group;
    }

    public Participant AddParticipant(Camp camp, Group group, Guid? guardianUserId = null)
    {
        var participant = new Participant
        {
            participant_id = Guid.NewGuid(),
            camp_id = camp.camp_id,
            group_id = group.group_id,
            child_user_id = Guid.NewGuid(),
            joined_at = DateTime.UtcNow,
            is_active = true
        };
        Participants.Add(participant);

        if (guardianUserId is not null)
        {
            var scope = new ParticipantGuardianScope
            {
                participant_guardian_scope_id = Guid.NewGuid(),
                participant_id = participant.participant_id,
                guardian_user_id = guardianUserId.Value,
                in_scope_since = DateTime.UtcNow,
                is_active = true,
                Participant = participant
            };
            participant.GuardianScopes.Add(scope);
            GuardianScopes.Add(scope);
        }

        return participant;
    }
}

public class FakeCampRepository(FakeStore store) : ICampRepository
{
    public Task<Camp?> GetCampByIdAsync(Guid campId, CancellationToken ct = default) =>
        Task.FromResult(store.Camps.FirstOrDefault(c => c.camp_id == campId));

    public Task<List<Camp>> GetCampsByTenantIdAsync(int tenantId, CancellationToken ct = default) =>
        Task.FromResult(store.Camps.Where(c => c.tenant_id == tenantId).ToList());

    public Task<(List<Camp> Camps, int TotalCount)> GetCampsPageAsync(int tenantId, Guid? guardianUserId, CampStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        var query = store.Camps.Where(c => c.tenant_id == tenantId);

        if (status is not null)
        {
            query = query.Where(c => c.status == status);
        }

        if (guardianUserId is not null)
        {
            query = query.Where(c => HasAccess(c.camp_id, guardianUserId.Value));
        }

        var all = query.ToList();
        return Task.FromResult((all.Skip((page - 1) * pageSize).Take(pageSize).ToList(), all.Count));
    }

    public Task<bool> GuardianHasAccessAsync(Guid campId, Guid guardianUserId, CancellationToken ct = default) =>
        Task.FromResult(HasAccess(campId, guardianUserId));

    private bool HasAccess(Guid campId, Guid guardianUserId) =>
        store.GuardianScopes.Any(s =>
            s.guardian_user_id == guardianUserId &&
            s.is_active &&
            s.Participant!.camp_id == campId &&
            s.Participant.is_active);

    public void Add(Camp camp) => store.Camps.Add(camp);

    public void AddStatusHistory(CampStatusHistory history) => store.StatusHistory.Add(history);

    public void Remove(Camp camp) => store.Camps.Remove(camp);

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        store.SaveCount++;
        return Task.CompletedTask;
    }
}

public class FakeGroupRepository(FakeStore store) : IGroupRepository
{
    public Task<List<Group>> GetGroupsByCampIdAsync(Guid campId, CancellationToken ct = default) =>
        Task.FromResult(store.Groups.Where(g => g.camp_id == campId).ToList());

    public Task<Group?> GetGroupByIdAsync(Guid campId, Guid groupId, CancellationToken ct = default) =>
        Task.FromResult(store.Groups.FirstOrDefault(g => g.camp_id == campId && g.group_id == groupId));

    public Task<bool> HasActiveParticipantsAsync(Guid groupId, CancellationToken ct = default) =>
        Task.FromResult(store.Participants.Any(p => p.group_id == groupId && p.is_active));

    public void Add(Group group) => store.Groups.Add(group);

    public void Remove(Group group) => store.Groups.Remove(group);

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        store.SaveCount++;
        return Task.CompletedTask;
    }
}

public class FakeParticipantRepository(FakeStore store) : IParticipantRepository
{
    public Task<List<Participant>> GetActiveParticipantsByCampIdAsync(Guid campId, Guid? groupId = null, CancellationToken ct = default) =>
        Task.FromResult(store.Participants
            .Where(p => p.camp_id == campId && p.is_active && (groupId == null || p.group_id == groupId))
            .ToList());

    public Task<Participant?> GetParticipantByIdAsync(Guid campId, Guid participantId, CancellationToken ct = default) =>
        Task.FromResult(store.Participants.FirstOrDefault(p => p.camp_id == campId && p.participant_id == participantId));

    public Task<bool> IsActiveParticipantAsync(Guid campId, Guid childUserId, CancellationToken ct = default) =>
        Task.FromResult(store.Participants.Any(p => p.camp_id == campId && p.child_user_id == childUserId && p.is_active));

    public void Add(Participant participant) => store.Participants.Add(participant);

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        store.SaveCount++;
        return Task.CompletedTask;
    }
}

public class FakeUserSnapshotRepository(FakeStore store) : IUserSnapshotRepository
{
    public Task<Dictionary<Guid, string>> GetDisplayNamesAsync(IEnumerable<Guid> userIds, CancellationToken ct = default) =>
        Task.FromResult(userIds
            .Distinct()
            .Where(store.DisplayNames.ContainsKey)
            .ToDictionary(id => id, id => store.DisplayNames[id]));
}

// Onthoudt welke events gepubliceerd werden
public class FakePublishEndpoint : IPublishEndpoint
{
    public List<object> Published { get; } = [];

    public Task Publish<T>(T message, CancellationToken cancellationToken = default) where T : class
    {
        Published.Add(message);
        return Task.CompletedTask;
    }

    public Task Publish<T>(T message, IPipe<PublishContext<T>> publishPipe, CancellationToken cancellationToken = default) where T : class => Publish(message, cancellationToken);

    public Task Publish<T>(T message, IPipe<PublishContext> publishPipe, CancellationToken cancellationToken = default) where T : class => Publish(message, cancellationToken);

    public Task Publish(object message, CancellationToken cancellationToken = default) => Publish<object>(message, cancellationToken);

    public Task Publish(object message, IPipe<PublishContext> publishPipe, CancellationToken cancellationToken = default) => Publish<object>(message, cancellationToken);

    public Task Publish(object message, Type messageType, CancellationToken cancellationToken = default) => Publish<object>(message, cancellationToken);

    public Task Publish(object message, Type messageType, IPipe<PublishContext> publishPipe, CancellationToken cancellationToken = default) => Publish<object>(message, cancellationToken);

    public Task Publish<T>(object values, CancellationToken cancellationToken = default) where T : class => Publish<object>(values, cancellationToken);

    public Task Publish<T>(object values, IPipe<PublishContext<T>> publishPipe, CancellationToken cancellationToken = default) where T : class => Publish<object>(values, cancellationToken);

    public Task Publish<T>(object values, IPipe<PublishContext> publishPipe, CancellationToken cancellationToken = default) where T : class => Publish<object>(values, cancellationToken);

    public ConnectHandle ConnectPublishObserver(IPublishObserver observer) => throw new NotSupportedException();
}

public class FakeTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
