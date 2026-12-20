using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;
using KampConnect.Camp.Data.Entity.Groups;

namespace KampConnect.Camp.Data.Entity.Participants;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;

[Table("cmp_participant", Schema = "camp")]
public class Participant
{
    #region Properties
    [Key]
    public Guid participant_id { get; set; }

    [Required]
    public Guid camp_id { get; set; }

    public Guid? group_id { get; set; }

    [Required]
    public Guid child_user_id { get; set; }

    [Required]
    public DateTime joined_at { get; set; }

    public DateTime? left_at { get; set; }

    [Required]
    public bool is_active { get; set; }
    #endregion

    #region Navigation Properties
    [ForeignKey(nameof(camp_id))]
    public Camp? Camp { get; set; }

    [ForeignKey(nameof(group_id))]
    public Group? Group { get; set; }

    public ICollection<ParticipantGuardianScope> GuardianScopes { get; set; } = new List<ParticipantGuardianScope>();
    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
