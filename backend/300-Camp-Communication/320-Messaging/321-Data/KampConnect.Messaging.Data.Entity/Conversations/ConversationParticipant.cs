using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Messaging.Data.Entity.Conversations;

[Table("msg_conversation_participant", Schema = "messaging")]
public class ConversationParticipant
{
    #region Properties
    public Guid conversation_participant_id { get; set; }

    public Guid conversation_id { get; set; }

    public Guid user_id { get; set; }

    public DateTime joined_at { get; set; }

    public DateTime? left_at { get; set; }

    public Guid? last_read_message_id { get; set; }

    public DateTime? last_read_at { get; set; }

    public bool is_muted { get; set; }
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
