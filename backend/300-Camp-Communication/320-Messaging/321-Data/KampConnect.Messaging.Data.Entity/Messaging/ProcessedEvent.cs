using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Messaging.Data.Entity.Messaging;

// Al verwerkte events, zodat consumers idempotent zijn
[Table("msg_processed_event", Schema = "messaging")]
public class ProcessedEvent
{
    #region Properties
    [Key]
    public Guid event_id { get; set; }

    [Required]
    public string event_name { get; set; } = string.Empty;

    [Required]
    public DateTime processed_at { get; set; }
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
