using KampConnect.Messaging.Data.Context.Implementation;
using KampConnect.Messaging.Data.Interface.Repository;
using Microsoft.EntityFrameworkCore;

namespace KampConnect.Messaging.Data.Repository.Implementation;

/// <summary>
/// Lock via PostgreSQL (advisory lock). Zonder lock kunnen GroupCreated en StaffAssigned tegelijk lopen,
/// elkaars rijen nog niet zien, en zou de leiding nooit in de groepschat komen.
/// De lock valt vanzelf weg op het einde van de transactie.
/// </summary>
public class MessagingLock(KampConnectMessagingDbContext context) : IMessagingLock
{
    public async Task RunAsync(string key, Func<Task> action, CancellationToken ct = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        await context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);

        await action();

        await transaction.CommitAsync(ct);
    }
}
