using KampConnect.Camp.Business.Contracts.ClassTypes;
using KampConnect.Camp.Business.Contracts.ClassTypes.Dtos;

namespace KampConnect.Camp.Business.Logic.Mapping;

using Camp = KampConnect.Camp.Data.Entity.Camps.Camp;
using EntityCampStatus = KampConnect.Camp.Data.Entity.Camps.CampStatus;

internal static class CampMapper
{
    public static CampDto ToDto(this Camp camp)
    {
        return new CampDto(CampId: camp.camp_id,
                           Name: camp.name,
                           Description: camp.description,
                           Location: camp.location,
                           StartDate: camp.start_date,
                           EndDate: camp.end_date,
                           AgeMin: camp.age_min,
                           AgeMax: camp.age_max,
                           Status: camp.status.ToContract(),
                           IsPublished: camp.is_published,
                           PublishedAt: camp.published_at,
                           CreatedAt: camp.created_at,
                           UpdatedAt: camp.updated_at);
    }

    // Contracts kennen de data-laag niet, dus de enums worden hier vertaald
    public static CampStatus ToContract(this EntityCampStatus status)
    {
        return status switch
        {
            EntityCampStatus.concept => CampStatus.Concept,
            EntityCampStatus.active => CampStatus.Active,
            EntityCampStatus.passed => CampStatus.Passed,
            EntityCampStatus.archived => CampStatus.Archived,
            _ => throw new InvalidOperationException($"Invalid camp status: {status}")
        };
    }

    public static EntityCampStatus ToEntity(this CampStatus status)
    {
        return status switch
        {
            CampStatus.Concept => EntityCampStatus.concept,
            CampStatus.Active => EntityCampStatus.active,
            CampStatus.Passed => EntityCampStatus.passed,
            CampStatus.Archived => EntityCampStatus.archived,
            _ => throw new InvalidOperationException($"Invalid camp status: {status}")
        };
    }
}
