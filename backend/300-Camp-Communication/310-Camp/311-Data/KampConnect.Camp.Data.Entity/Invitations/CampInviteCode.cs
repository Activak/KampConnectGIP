using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Camp.Data.Entity.Invitations;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;

[Table("cmp_invite_code", Schema = "camp")]
public class CampInviteCode
{
    #region Properties
    [Key]
    public Guid invite_code_id { get; set; }

    [Required]
    public Guid camp_id { get; set; }

    [Required]
    public InviteCodePurpose purpose { get; set; }

    [Required]
    [MaxLength(16)]
    public required string code { get; set; }
    
    [Required]
    public required Guid created_by_user_id { get; set; }

    public int? max_uses { get; set; }

    [Required]
    public required int use_count { get; set; }

    [Required]
    public required DateTime created_at { get; set; }
    
    public DateTime? updated_at { get; set; }
    
    // Altijd ingevuld: zonder keuze vult de business-laag een standaard in
    [Required]
    public required DateTime expires_at { get; set; }

    public DateTime? revoked_at { get; set; }

    public Guid? revoked_by_user_id { get; set; }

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
