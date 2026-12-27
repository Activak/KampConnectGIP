using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Messaging.Data.Entity.Memberships;

/// <summary>
/// Read model: goedgekeurde ouder van een kind in een kamp (GuardianApproved).
/// Bewust geen foreign key naar het kind: dit event kan vóór ParticipantAdded aankomen.
/// </summary>
[Table("msg_camp_guardian", Schema = "messaging")]
public class CampGuardian
{
    #region Properties
    public Guid participant_id { get; set; }

    public Guid guardian_user_id { get; set; }

    public int tenant_id { get; set; }

    public Guid camp_id { get; set; }
    #endregion

    #region ToString
    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
