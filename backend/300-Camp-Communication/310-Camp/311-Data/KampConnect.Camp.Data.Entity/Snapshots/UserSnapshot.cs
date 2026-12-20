using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Camp.Data.Entity.Snapshots;

// Read model van de User-service (namen tonen zonder synchrone call)
[Table("cmp_user_snapshot", Schema = "camp")]
public class UserSnapshot
{
    #region Properties
    [Key]
    public Guid user_id { get; set; }

    [Required]
    public string display_name { get; set; } = string.Empty;

    public DateOnly? birth_date { get; set; }

    [Required]
    public bool is_active { get; set; }

    [Required]
    public DateTime updated_at { get; set; }
    #endregion

    #region Navigation Properties

    #endregion

    #region ToString

    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
