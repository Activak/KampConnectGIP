using System.Security.Cryptography;
using KampConnect.Camp.Data.Entity.Invitations;

namespace KampConnect.Camp.Business.Logic.Helpers;

// Regels voor kampcodes: genereren, normaliseren en bepalen of een code nog bruikbaar is
internal static class InviteCodeRules
{
    // Geen 0/O, 1/I/L: die worden bij het overtypen verward
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public const int CodeLength = 8;

    // Standaard geldigheid als de leiding niets kiest
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(365);

    // Cryptografisch willekeurig: Random is voorspelbaar en dus te raden
    public static string Generate() => RandomNumberGenerator.GetString(Alphabet, CodeLength);

    // Zelfde vorm als in de database: zonder spaties of streepjes, in hoofdletters ("k7rm-4qxp" → "K7RM4QXP")
    public static string Normalize(string input) =>
        new string(input.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    // Actief = niet ingetrokken, niet vervallen en het maximum niet bereikt
    public static bool IsActive(CampInviteCode code, DateTime now) =>
        code.revoked_at is null
        && code.expires_at > now
        && (code.max_uses is null || code.use_count < code.max_uses);
}
