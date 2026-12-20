using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;
using KampConnect.Camp.Business.Contracts.ClassTypes.Results;
using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Contracts.Requests;
using KampConnect.Camp.Business.Logic.Helpers;
using KampConnect.Camp.Business.Logic.Mapping;
using KampConnect.Camp.Data.Entity.Camps;
using KampConnect.Camp.Data.Interface.Repository;
using KampConnect.Shared.Messaging.Contracts.Camp;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace KampConnect.Camp.Business.Logic.Implementation;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;
using CampStatus = KampConnect.Camp.Business.Contracts.ClassTypes.CampStatus;
using EntityCampStatus = KampConnect.Camp.Data.Entity.Camps.CampStatus;

public class CampService(
    ICampRepository campRepository,
    IPublishEndpoint publishEndpoint,
    TimeProvider timeProvider,
    ILogger<CampService> logger) : ICampService
{
    #region GetCampsAsync
    public async Task<CampResult> GetCampsAsync(CampUserContext user, CampStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        var validator = new CampValidator().Paging(page, pageSize);
        if (!validator.IsValid) return CampResult.Invalid(validator.Errors);

        // Leiding ziet alle kampen van de organisatie, een ouder enkel die van zijn kinderen
        Guid? guardianUserId = user.IsStaff ? null : user.UserId;

        var (camps, totalCount) = await campRepository.GetCampsPageAsync(user.TenantId, guardianUserId, status?.ToEntity(), page, pageSize, ct);

        var result = new PageDto<CampDto>(Items: camps.Select(c => c.ToDto()).ToList(),
                                          Page: page,
                                          PageSize: pageSize,
                                          TotalCount: totalCount);

        return CampResult.Ok(camps: result);
    }
    #endregion

    #region GetCampByIdAsync
    public async Task<CampResult> GetCampByIdAsync(CampUserContext user, Guid campId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: false, ct);
        if (camp is null)
        {
            return CampResult.Fail(error);
        }

        return CampResult.Ok(camp: camp.ToDto());
    }
    #endregion

    #region CreateCampAsync
    public async Task<CampResult> CreateCampAsync(CampUserContext user, CampCreate request, CancellationToken ct = default)
    {
        // Zet validator op met de regels uit het databaseschema
        var validator = new CampValidator()
            .RequiredText("Name", request.Name, 150)
            .OptionalText("Location", request.Location, 200)
            .Period(request.StartDate, request.EndDate)
            .Ages(request.AgeMin, request.AgeMax);

        if (!validator.IsValid) return CampResult.Invalid(validator.Errors);

        if (!user.IsStaff)
        {
            return CampResult.Fail(CampError.NotAuthorized);
        }

        // TODO: synchroon bij de Tenant-service nagaan of de formule nog een kamp toelaat (-> 409).

        var now = timeProvider.GetUtcNow().UtcDateTime;

        // Maak nieuw kamp aan, altijd als concept en niet gepubliceerd
        var camp = new Camp
        {
            camp_id = Guid.NewGuid(),
            tenant_id = user.TenantId,
            name = request.Name.Trim(),
            description = request.Description?.Trim(),
            location = request.Location?.Trim(),
            start_date = request.StartDate,
            end_date = request.EndDate,
            age_min = request.AgeMin,
            age_max = request.AgeMax,
            status = EntityCampStatus.concept,
            is_published = false,
            created_at = now
        };

        campRepository.Add(camp);

        // Eerste status meteen in de geschiedenis
        campRepository.AddStatusHistory(new CampStatusHistory
        {
            camp_status_history_id = Guid.NewGuid(),
            camp_id = camp.camp_id,
            from_status = null,
            to_status = camp.status,
            changed_at = now
        });

        await campRepository.SaveChangesAsync(ct);

        // TODO: via cmp_outbox_message laten lopen, zodat opslaan en publiceren samen slagen of falen.
        await publishEndpoint.Publish(new CampCreated
        {
            CampId = camp.camp_id,
            TenantId = camp.tenant_id,
            CreatedByUserId = user.UserId,
            Name = camp.name,
            StartDate = camp.start_date,
            EndDate = camp.end_date
        }, ct);

        logger.LogInformation("Camp {CampId} created for tenant {TenantId} by user {UserId}", camp.camp_id, camp.tenant_id, user.UserId);

        return CampResult.Ok(camp: camp.ToDto());
    }
    #endregion

    #region UpdateCampAsync
    public async Task<CampResult> UpdateCampAsync(CampUserContext user, Guid campId, CampUpdate request, CancellationToken ct = default)
    {
        var validator = new CampValidator()
            .RequiredText("Name", request.Name, 150)
            .OptionalText("Location", request.Location, 200)
            .Period(request.StartDate, request.EndDate)
            .Ages(request.AgeMin, request.AgeMax);

        if (!validator.IsValid) return CampResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return CampResult.Fail(error);
        }

        camp.name = request.Name.Trim();
        camp.description = request.Description?.Trim();
        camp.location = request.Location?.Trim();
        camp.start_date = request.StartDate;
        camp.end_date = request.EndDate;
        camp.age_min = request.AgeMin;
        camp.age_max = request.AgeMax;
        camp.updated_at = timeProvider.GetUtcNow().UtcDateTime;

        await campRepository.SaveChangesAsync(ct);

        return CampResult.Ok(camp: camp.ToDto());
    }
    #endregion

    #region DeleteCampAsync
    public async Task<CampResult> DeleteCampAsync(CampUserContext user, Guid campId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return CampResult.Fail(error);
        }

        // Gepubliceerde kampen blijven bestaan (ouders en andere services kennen ze al)
        if (camp.is_published)
        {
            return CampResult.Fail(CampError.AlreadyPublished);
        }

        campRepository.Remove(camp);
        await campRepository.SaveChangesAsync(ct);

        logger.LogInformation("Camp {CampId} deleted by user {UserId}", camp.camp_id, user.UserId);

        return CampResult.Ok();
    }
    #endregion

    #region PublishCampAsync
    public async Task<CampResult> PublishCampAsync(CampUserContext user, Guid campId, CancellationToken ct = default)
    {
        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return CampResult.Fail(error);
        }

        if (camp.is_published)
        {
            return CampResult.Fail(CampError.AlreadyPublished);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        camp.is_published = true;
        camp.published_at = now;
        camp.updated_at = now;

        await campRepository.SaveChangesAsync(ct);

        await publishEndpoint.Publish(new CampPublished
        {
            CampId = camp.camp_id,
            TenantId = camp.tenant_id,
            PublishedAt = now
        }, ct);

        logger.LogInformation("Camp {CampId} published by user {UserId}", camp.camp_id, user.UserId);

        return CampResult.Ok(camp: camp.ToDto());
    }
    #endregion

    #region UpdateStatusAsync
    public async Task<CampResult> UpdateStatusAsync(CampUserContext user, Guid campId, CampStatusUpdate request, CancellationToken ct = default)
    {
        var validator = new CampValidator().Required("Status", request.Status);
        if (!validator.IsValid) return CampResult.Invalid(validator.Errors);

        var (camp, error) = await CampAccess.CheckAsync(campRepository, user, campId, requireStaff: true, ct);
        if (camp is null)
        {
            return CampResult.Fail(error);
        }

        var newStatus = request.Status!.Value.ToEntity();

        // Enkel de volgende stap is toegelaten (geen stappen overslaan of terugkeren)
        if (!StatusHelper.IsNextStep(camp.status, newStatus))
        {
            return CampResult.Fail(CampError.InvalidStatusTransition);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        campRepository.AddStatusHistory(new CampStatusHistory
        {
            camp_status_history_id = Guid.NewGuid(),
            camp_id = camp.camp_id,
            from_status = camp.status,
            to_status = newStatus,
            changed_at = now
        });

        camp.status = newStatus;
        camp.updated_at = now;

        await campRepository.SaveChangesAsync(ct);

        if (newStatus == EntityCampStatus.passed)
        {
            await publishEndpoint.Publish(new CampEnded
            {
                CampId = camp.camp_id,
                TenantId = camp.tenant_id,
                EndedAt = now
            }, ct);
        }

        logger.LogInformation("Camp {CampId} status changed to {Status} by user {UserId}", camp.camp_id, newStatus, user.UserId);

        return CampResult.Ok(camp: camp.ToDto());
    }
    #endregion
}
