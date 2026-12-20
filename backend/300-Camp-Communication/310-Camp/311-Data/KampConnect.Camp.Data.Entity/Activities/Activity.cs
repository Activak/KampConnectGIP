using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;
using KampConnect.Camp.Data.Entity.Groups;

namespace KampConnect.Camp.Data.Entity.Activities;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;

[Table("cmp_activity", Schema = "camp")]
public class Activity
{
    #region Properties
    [Key]
    public Guid activity_id { get; set; }

    [Required]
    public Guid camp_id { get; set; }

    // Leeg = activiteit voor het hele kamp
    public Guid? group_id { get; set; }

    [Required]
    public string title { get; set; } = string.Empty;

    public string? description { get; set; }

    [Required]
    public DateTime starts_at { get; set; }

    public DateTime? ends_at { get; set; }

    [Required]
    public DateTime created_at { get; set; }

    public DateTime? updated_at { get; set; }
    #endregion

    #region Navigation Properties
    [ForeignKey(nameof(camp_id))]
    public Camp? Camp { get; set; }

    [ForeignKey(nameof(group_id))]
    public Group? Group { get; set; }
    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
