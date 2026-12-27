using System;
using System.Collections.Generic;
using System.Text;
using KampConnect.Messaging.Data.Entity.Messages;

namespace KampConnect.Messaging.Data.Interface.Repository;

public interface IMessageRepository
{
    public Task<List<Message>> GetMessagesAsync(Guid conversationId,  Guid? beforeMessageId, int limit, CancellationToken ct = default);

    public Task<Message?> GetMessageByIdAsync(Guid conversationId, Guid messageId, CancellationToken ct = default);

    public void Add(Message message);

    public Task SaveChangesAsync(CancellationToken ct = default);

}
