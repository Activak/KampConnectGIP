using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KampConnect.Shared.Logging.Config.Tools;

namespace KampConnect.Identity.Data.Entity.Users;

/// <summary>
/// Een passkey (WebAuthn-credential) van een gebruiker.
/// <para>
/// We bewaren enkel de <b>publieke</b> sleutel: de private sleutel verlaat het toestel van de
/// gebruiker nooit. Daarom is hier niets versleuteld (in tegenstelling tot <see cref="UserMfa"/>).
/// Een gebruiker kan meerdere passkeys hebben (bv. gsm en laptop).
/// </para>
/// <para>
/// De "user handle" die de browser bij het inloggen terugstuurt, is gewoon de bytes van
/// <see cref="User.user_id"/> (willekeurige Guid, dus geen persoonsgegevens).
/// </para>
/// </summary>
[Table("sec_user_passkey", Schema = "users")]
public class UserPasskey
{
    #region Properties
    [Key]
    public int user_passkey_id { get; set; }

    public required Guid user_id { get; set; }

    /// <summary>Id van de credential zoals het toestel hem aanmaakte (uniek).</summary>
    [MaxLength(1023)]
    public required byte[] credential_id { get; set; }

    /// <summary>Publieke sleutel in COSE-formaat; hiermee controleren we de handtekening bij het inloggen.</summary>
    public required byte[] public_key { get; set; }

    /// <summary>
    /// Teller van het toestel. Moet bij elke login stijgen (tenzij het toestel altijd 0 stuurt);
    /// daalt hij, dan is de passkey mogelijk gekloond.
    /// </summary>
    public required long sign_count { get; set; }

    /// <summary>Type toestel/wachtwoordbeheerder (AAGUID), handig om later een naam te tonen.</summary>
    public Guid aaguid { get; set; }

    /// <summary>Hoe de browser het toestel kan bereiken (bv. "internal,hybrid"), komma-gescheiden.</summary>
    [MaxLength(100)]
    public string? transports { get; set; }

    /// <summary>Mag de passkey gesynchroniseerd worden (iCloud-sleutelhanger, Google-wachtwoordbeheer …)?</summary>
    public required bool is_backup_eligible { get; set; }

    /// <summary>Is de passkey effectief gesynchroniseerd?</summary>
    public required bool is_backed_up { get; set; }

    /// <summary>Naam voor de gebruiker (bv. "Passkey van 29/12/2026").</summary>
    [MaxLength(100)]
    public string? name { get; set; }

    public DateTime? last_used { get; set; }

    public required DateTime creation_timestamp { get; set; }

    public DateTime? modification_timestamp { get; set; }
    #endregion

    #region Navigation Properties
    [ForeignKey(nameof(user_id))]
    public User? User { get; set; }
    #endregion

    #region ToString
    public override string ToString()
    {
        return this.DumpObject();
    }
    #endregion
}
