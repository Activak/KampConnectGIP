using KampConnect.Messaging.Data.Entity.Messaging;

namespace KampConnect.Messaging.Data.Interface.Repository;


public interface IProcessedEventRepository
{
    public Task<bool> IsEventProcessedAsync(Guid eventId, CancellationToken ct = default);

    public void AddProcessedEvent(ProcessedEvent processedEvent);
}
