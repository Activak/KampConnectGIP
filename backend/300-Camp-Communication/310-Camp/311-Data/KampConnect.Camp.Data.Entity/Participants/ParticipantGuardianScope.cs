using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Camp.Data.Entity.Participants;

// Welke ouder (guardian) mag welke deelnemer zien, en sinds/tot wanneer
[Table("cmp_participant_guardian_scope", Schema = "camp")]
public class ParticipantGuardianScope
{
    #region Properties
    [Key]
    public Guid participant_guardian_scope_id { get; set; }

    [Required]
    public Guid participant_id { get; set; }

    [Required]
    public Guid guardian_user_id { get; set; }

    [Required]
    public DateTime in_scope_since { get; set; }

    public DateTime? in_scope_until { get; set; }

    [Required]
    public bool is_active { get; set; }
    #endregion

    #region Navigation Properties
    [ForeignKey(nameof(participant_id))]
    public Participant? Participant { get; set; }
    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
