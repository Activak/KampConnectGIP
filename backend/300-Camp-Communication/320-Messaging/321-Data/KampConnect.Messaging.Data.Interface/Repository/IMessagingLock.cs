namespace KampConnect.Messaging.Data.Interface.Repository;

/// <summary>Voert werk uit in één transactie, met een lock per sleutel over alle instanties heen.</summary>
public interface IMessagingLock
{
    public Task RunAsync(string key, Func<Task> action, CancellationToken ct = default);
}
