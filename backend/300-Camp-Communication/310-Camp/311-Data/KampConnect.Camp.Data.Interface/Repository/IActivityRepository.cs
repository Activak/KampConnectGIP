using KampConnect.Camp.Data.Entity.Activities;

namespace KampConnect.Camp.Data.Interface.Repository;

public interface IActivityRepository
{
    // Programma van een kamp; met groupId: activiteiten van die groep + die voor het hele kamp
    public Task<List<Activity>> GetActivitiesByCampIdAsync(Guid campId, Guid? groupId = null, CancellationToken ct = default);

    public Task<Activity?> GetActivityByIdAsync(Guid campId, Guid activityId, CancellationToken ct = default);

    public void Add(Activity activity);

    public void Remove(Activity activity);

    public Task SaveChangesAsync(CancellationToken ct = default);
}
