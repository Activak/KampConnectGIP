using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Camp.Data.Entity.Messaging;

// Events die nog naar de bus moeten (transactional outbox)
[Table("cmp_outbox_message", Schema = "camp")]
public class OutboxMessage
{
    #region Properties
    [Key]
    public Guid outbox_message_id { get; set; }

    [Required]
    public string event_name { get; set; } = string.Empty;

    // JSON van het event (jsonb)
    [Required]
    public string payload { get; set; } = string.Empty;

    public Guid? correlation_id { get; set; }

    [Required]
    public DateTime occurred_at { get; set; }

    public DateTime? published_at { get; set; }
    #endregion

    #region Navigation Properties

    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
