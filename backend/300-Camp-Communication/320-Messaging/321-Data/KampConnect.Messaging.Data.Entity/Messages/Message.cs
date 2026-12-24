using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Messaging.Data.Entity.Conversations;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Messaging.Data.Entity.Messages;

[Table("msg_message", Schema = "messaging")]
public class Message
{
    #region Properties
    public Guid message_id { get; set; }

    public Guid conversation_id { get; set; }

    public Guid sender_user_id { get; set; }

    public string body { get; set; } = string.Empty;

    public DateTime sent_at { get; set; }

    public DateTime? edited_at { get; set; }

    public DateTime? deleted_at { get; set; }
    #endregion

    #region Navigation Properties
    [ForeignKey(nameof(conversation_id))]
    public Conversation? Conversation { get; set; }
    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
