using KampConnect.Camp.Data.Context.Implementation;
using KampConnect.Camp.Data.Entity.Activities;
using KampConnect.Camp.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Camp.Data.Repository.Implementation;

public class ActivityRepository(KampConnectCampDbContext dbContext) : IActivityRepository
{
    public Task<List<Activity>> GetActivitiesByCampIdAsync(Guid campId, Guid? groupId = null, CancellationToken ct = default)
    {
        var query = dbContext.Activities
            .AsNoTracking()
            .Where(a => a.camp_id == campId);

        // Activiteiten van de groep + die voor het hele kamp
        if (groupId is not null)
        {
            query = query.Where(a => a.group_id == groupId || a.group_id == null);
        }

        return query.OrderBy(a => a.starts_at).ToListAsync(ct);
    }

    public Task<Activity?> GetActivityByIdAsync(Guid campId, Guid activityId, CancellationToken ct = default) =>
        dbContext.Activities.FirstOrDefaultAsync(a => a.camp_id == campId && a.activity_id == activityId, ct);

    public void Add(Activity activity) => dbContext.Activities.Add(activity);

    public void Remove(Activity activity) => dbContext.Activities.Remove(activity);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
