using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Messaging.Data.Entity.Memberships;

/// <summary>Read model: leiding van een kamp, bijgehouden via StaffAssigned en StaffRevoked.</summary>
[Table("msg_camp_staff", Schema = "messaging")]
public class CampStaff
{
    #region Properties
    public Guid staff_assignment_id { get; set; }

    public int tenant_id { get; set; }

    public Guid camp_id { get; set; }

    // Leeg = leiding voor het hele kamp, dus in elke groepschat
    public Guid? group_id { get; set; }

    public Guid staff_user_id { get; set; }

    public bool is_active { get; set; }
    #endregion

    #region ToString
    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
