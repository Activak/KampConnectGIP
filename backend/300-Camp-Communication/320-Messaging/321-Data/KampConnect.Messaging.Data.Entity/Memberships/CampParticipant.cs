using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Messaging.Data.Entity.Memberships;

/// <summary>Read model: kind in een kamp, bijgehouden via ParticipantAdded, ParticipantMoved en ParticipantRemoved.</summary>
[Table("msg_camp_participant", Schema = "messaging")]
public class CampParticipant
{
    #region Properties
    public Guid participant_id { get; set; }

    public int tenant_id { get; set; }

    public Guid camp_id { get; set; }

    public Guid? group_id { get; set; }

    public Guid child_user_id { get; set; }

    // Tijdstip van de laatste verplaatsing, zodat een ouder event een nieuwer niet overschrijft
    public DateTime? group_changed_at { get; set; }

    public bool is_active { get; set; }
    #endregion

    #region ToString
    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
