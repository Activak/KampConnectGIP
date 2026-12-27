namespace KampConnect.Messaging.Business.Contracts.Requests;

public record DirectConversationCreate(Guid UserId);

// Nullable, zodat een ontbrekende waarde een fout geeft in plaats van stil false te worden
public record ConversationMute(bool? IsMuted);

public record ConversationRead(Guid MessageId);
