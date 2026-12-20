using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;
using KampConnect.Camp.Data.Entity.Groups;

namespace KampConnect.Camp.Data.Entity.Staff;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;

[Table("cmp_staff_assignment", Schema = "camp")]
public class StaffAssignment
{
    #region Properties
    [Key]
    public Guid staff_assignment_id { get; set; }

    [Required]
    public Guid camp_id { get; set; }

    // Leeg = toewijzing voor het hele kamp
    public Guid? group_id { get; set; }

    [Required]
    public Guid staff_user_id { get; set; }

    [Required]
    public StaffRole staff_role { get; set; }

    [Required]
    public DateTime assigned_at { get; set; }

    public DateTime? revoked_at { get; set; }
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
