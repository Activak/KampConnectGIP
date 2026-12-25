namespace KampConnect.Messaging.Business.Contracts.ClassTypes;

/// <summary>Wie roept de Messaging-service aan: organisatie en gebruiker uit het token.</summary>
public record MessagingUserContext(int TenantId, Guid UserId);
