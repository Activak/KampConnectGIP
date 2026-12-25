using System;
using System.Collections.Generic;
using System.Text;
using KampConnect.Messaging.Business.Contracts.ClassTypes;
using KampConnect.Messaging.Business.Contracts.ClassTypes.Results;
using KampConnect.Messaging.Business.Contracts.Requests;

namespace KampConnect.Messaging.Business.Contracts.Interfaces;

public interface IMessageService
{
    public Task<MessageResult> SendMessageAsync(MessagingUserContext user, Guid conversationId, MessageCreate request, CancellationToken ct =  default);

    public Task<MessageResult> GetMessagesAsync(MessagingUserContext user, Guid conversationId, Guid? beforeMessageId, int limit, CancellationToken ct = default);
}
