using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Data.Interface.Repository;

namespace KampConnect.Camp.Business.Logic.Helpers;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;

// Gedeelde autorisatie: kamp opzoeken binnen de organisatie en rol/ouder-toegang controleren
internal static class CampAccess
{
    public static async Task<(Camp? Camp, CampError Error)> CheckAsync(
        ICampRepository campRepository,
        CampUserContext user,
        Guid campId,
        bool requireStaff,
        CancellationToken ct)
    {
        var camp = await campRepository.GetCampByIdAsync(campId, ct);

        // Kamp van een andere organisatie = niet gevonden (we verraden niet dat het bestaat)
        if (camp is null || camp.tenant_id != user.TenantId)
        {
            return (null, CampError.CampNotFound);
        }

        if (user.IsStaff)
        {
            return (camp, CampError.None);
        }

        if (requireStaff)
        {
            return (null, CampError.NotAuthorized);
        }

        // Ouder: enkel als een van zijn kinderen actief deelneemt
        if (!await campRepository.GuardianHasAccessAsync(campId, user.UserId, ct))
        {
            return (null, CampError.NotAuthorized);
        }

        return (camp, CampError.None);
    }
}
