using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;
using KampConnect.Camp.Data.Entity.Activities;
using KampConnect.Camp.Data.Entity.Groups;
using KampConnect.Camp.Data.Entity.Participants;
using KampConnect.Camp.Data.Entity.Staff;
using KampConnect.Camp.Data.Entity.Invitations;

namespace KampConnect.Camp.Data.Entity.Camps;

[Table("cmp_camp", Schema = "camp")]
public class Camp
{
    #region Properties
    [Key]
    public Guid camp_id { get; set; }

    [Required]
    public int tenant_id { get; set; }

    [Required]
    public string name { get; set; } = string.Empty;

    public string? description { get; set; }

    public string? location { get; set; }

    [Required]
    public DateOnly start_date { get; set; }

    [Required]
    public DateOnly end_date { get; set; }

    public int? age_min { get; set; }

    public int? age_max { get; set; }

    [Required]
    public CampStatus status { get; set; }

    [Required]
    public bool is_published { get; set; }

    public DateTime? published_at { get; set; }

    [Required]
    public DateTime created_at { get; set; }

    public DateTime? updated_at { get; set; }
    #endregion

    #region Navigation Properties
    public ICollection<CampStatusHistory> StatusHistory { get; set; } = new List<CampStatusHistory>();

    public ICollection<Group> Groups { get; set; } = new List<Group>();

    public ICollection<Participant> Participants { get; set; } = new List<Participant>();

    public ICollection<StaffAssignment> StaffAssignments { get; set; } = new List<StaffAssignment>();

    public ICollection<Activity> Activities { get; set; } = new List<Activity>();

    public ICollection<CampInviteCode> InviteCodes { get; set; } = new List<CampInviteCode>();

    public ICollection<CampJoinRequest> JoinRequests { get; set; } = new List<CampJoinRequest>();
    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
