using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Camp.Data.Entity.Camps;

[Table("cmp_camp_status_history", Schema = "camp")]
public class CampStatusHistory
{
    #region Properties
    [Key]
    public Guid camp_status_history_id { get; set; }

    [Required]
    public Guid camp_id { get; set; }

    // Leeg bij de eerste status (aanmaak van het kamp)
    public CampStatus? from_status { get; set; }

    [Required]
    public CampStatus to_status { get; set; }

    [Required]
    public DateTime changed_at { get; set; }
    #endregion

    #region Navigation Properties
    [ForeignKey(nameof(camp_id))]
    public Camp? Camp { get; set; }
    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
