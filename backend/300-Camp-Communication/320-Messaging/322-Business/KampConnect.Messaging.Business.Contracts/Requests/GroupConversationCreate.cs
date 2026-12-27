namespace KampConnect.Messaging.Business.Contracts.Requests;

public record GroupConversationCreate(int TenantId, Guid CampId, Guid GroupId, string Title);