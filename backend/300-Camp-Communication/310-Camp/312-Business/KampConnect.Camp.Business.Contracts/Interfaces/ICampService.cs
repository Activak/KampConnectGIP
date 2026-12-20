using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Requests;

namespace KampConnect.Camp.Business.Contracts.Interfaces;

public interface ICampService
{
    // Kampen van de organisatie (ouder: enkel die van zijn kinderen)
    public Task<CampResult> GetCampsAsync(CampUserContext user, CampStatus? status, int page, int pageSize, CancellationToken ct = default);

    public Task<CampResult> GetCampByIdAsync(CampUserContext user, Guid campId, CancellationToken ct = default);

    public Task<CampResult> CreateCampAsync(CampUserContext user, CampCreate request, CancellationToken ct = default);

    public Task<CampResult> UpdateCampAsync(CampUserContext user, Guid campId, CampUpdate request, CancellationToken ct = default);

    // Enkel zolang het kamp niet gepubliceerd is
    public Task<CampResult> DeleteCampAsync(CampUserContext user, Guid campId, CancellationToken ct = default);

    public Task<CampResult> PublishCampAsync(CampUserContext user, Guid campId, CancellationToken ct = default);

    // Enkel de volgende stap in de levenscyclus
    public Task<CampResult> UpdateStatusAsync(CampUserContext user, Guid campId, CampStatusUpdate request, CancellationToken ct = default);
}
