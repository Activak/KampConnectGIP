using KampConnect.Camp.Data.Entity.Camps;

namespace KampConnect.Camp.Business.Logic.Helpers;

internal static class StatusHelper
{
    // Enkel de volgende stap in de levenscyclus: concept -> active -> passed -> archived
    public static bool IsNextStep(CampStatus current, CampStatus next)
    {
        return current switch
        {
            CampStatus.concept => next == CampStatus.active,
            CampStatus.active => next == CampStatus.passed,
            CampStatus.passed => next == CampStatus.archived,
            _ => false
        };
    }
}
