using System.Text.RegularExpressions;

namespace KampConnect.User.Business.Logic.Helpers;

/// <summary>
/// Normaliseert en valideert telefoonnummers in internationaal E.164-formaat (bv. +32470123456).
/// </summary>
public static partial class PhoneNumberHelper
{
    // '+' gevolgd door landcode (niet 0) en in totaal 8 tot 15 cijfers
    [GeneratedRegex(@"^\+[1-9]\d{7,14}$")]
    private static partial Regex E164();

    /// <summary>
    /// Verwijdert spaties, streepjes, punten en haakjes en zet een "00"-prefix om naar "+".
    /// Geeft null terug voor een lege invoer.
    /// </summary>
    public static string? Normalize(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return null;
        }

        var cleaned = new string(phoneNumber.Where(c => char.IsDigit(c) || c == '+').ToArray());

        if (cleaned.StartsWith("00"))
        {
            cleaned = "+" + cleaned[2..];
        }

        return cleaned;
    }

    /// <summary>
    /// Controleert of een (al genormaliseerd) nummer geldig E.164 is.
    /// </summary>
    public static bool IsValid(string phoneNumber) => E164().IsMatch(phoneNumber);
}
