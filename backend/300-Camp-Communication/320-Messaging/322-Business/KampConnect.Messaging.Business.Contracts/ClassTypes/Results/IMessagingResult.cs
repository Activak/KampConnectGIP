namespace KampConnect.Messaging.Business.Contracts.ClassTypes.Results;

/// <summary>Gemeenschappelijk deel van alle resultaten, zodat de controllers fouten op één plek vertalen.</summary>
public interface IMessagingResult
{
    public bool Succeeded { get; }

    public MessagingError Error { get; }

    public IDictionary<string, string[]>? ValidationErrors { get; }
}
