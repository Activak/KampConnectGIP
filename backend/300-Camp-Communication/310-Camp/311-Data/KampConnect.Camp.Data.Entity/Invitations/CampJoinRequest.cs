using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Camp.Data.Entity.Invitations;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;

// Aanvraag van een ouder (via een kampcode) om een kind in te schrijven; de leiding keurt goed of weigert
[Table("cmp_join_request", Schema = "camp")]
public class CampJoinRequest
{
    #region Properties
    [Key]
    public Guid join_request_id { get; set; }

    [Required]
    public Guid camp_id { get; set; }

    [Required]
    public Guid invite_code_id { get; set; }

    // Identity-id van de ouder (sub uit het token)
    [Required]
    public Guid guardian_user_id { get; set; }

    // User-service-id van het kind
    [Required]
    public Guid child_user_id { get; set; }

    // Zoals de ouder ze doorgaf: de leiding ziet zo wie ze goedkeurt
    [Required]
    [MaxLength(200)]
    public string child_display_name { get; set; } = string.Empty;

    public DateOnly? child_birth_date { get; set; }

    [Required]
    public JoinRequestStatus status { get; set; }

    [Required]
    public DateTime requested_at { get; set; }

    public DateTime? decided_at { get; set; }

    public Guid? decided_by_user_id { get; set; }

    // Ingevuld bij goedkeuring
    public Guid? participant_id { get; set; }
    #endregion

    #region Navigation Properties
    [ForeignKey(nameof(camp_id))]
    public Camp? Camp { get; set; }

    [ForeignKey(nameof(invite_code_id))]
    public CampInviteCode? InviteCode { get; set; }
    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
