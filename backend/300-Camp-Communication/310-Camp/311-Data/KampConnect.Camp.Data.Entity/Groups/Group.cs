using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;
using KampConnect.Camp.Data.Entity.Participants;

namespace KampConnect.Camp.Data.Entity.Groups;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;

[Table("cmp_group", Schema = "camp")]
public class Group
{
    #region Properties
    [Key]
    public Guid group_id { get; set; }

    [Required]
    public Guid camp_id { get; set; }

    [Required]
    public string name { get; set; } = string.Empty;

    public int? age_min { get; set; }

    public int? age_max { get; set; }

    [Required]
    public DateTime created_at { get; set; }

    public DateTime? updated_at { get; set; }
    #endregion

    #region Navigation Properties
    [ForeignKey(nameof(camp_id))]
    public Camp? Camp { get; set; }

    public ICollection<Participant> Participants { get; set; } = new List<Participant>();
    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
