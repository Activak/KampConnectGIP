using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Messaging.Data.Entity.Messaging;
using Microsoft.EntityFrameworkCore;
using KampConnect.Messaging.Data.Interface.Repository;
using KampConnect.Messaging.Data.Context.Implementation;

namespace KampConnect.Messaging.Data.Repository.Implementation;

public class ProcessedEventRepository(KampConnectMessagingDbContext context) : IProcessedEventRepository
{
    public Task<bool> IsEventProcessedAsync(Guid eventId, CancellationToken ct = default) =>
        context.ProcessedEvents.AnyAsync(e => e.event_id == eventId, ct);

    public void AddProcessedEvent(ProcessedEvent processedEvent) =>
        context.ProcessedEvents.Add(processedEvent);
}
