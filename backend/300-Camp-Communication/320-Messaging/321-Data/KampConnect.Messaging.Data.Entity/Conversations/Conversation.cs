using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Messaging.Data.Entity.Messages;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Messaging.Data.Entity.Conversations;

[Table("msg_conversation", Schema = "messaging")]
public class Conversation
{
    #region Properties
    public Guid conversation_id { get; set; }

    public required int tenant_id { get; set; }

    [Required]
    public required ConversationType conversation_type { get; set; }

    public ConversationAudience? conversation_audience { get; set; }

    public Guid? camp_id { get; set; }

    public Guid? group_id { get; set; }

    public string? title { get; set; }

    public required DateTime created_at { get; set; }

    public DateTime? last_message_at { get; set; }
    #endregion

    #region Navigation Properties
    public ICollection<ConversationParticipant> Participants { get; set; } = new List<ConversationParticipant>();

    public ICollection<Message> Messages { get; set; } = new List<Message>();
    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
