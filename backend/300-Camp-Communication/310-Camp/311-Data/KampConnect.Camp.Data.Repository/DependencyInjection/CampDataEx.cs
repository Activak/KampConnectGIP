using KampConnect.Camp.Data.Interface.Repository;
using KampConnect.Camp.Data.Repository.Implementation;

namespace Microsoft.Extensions.DependencyInjection;

public static class CampDataEx
{
    public static IServiceCollection AddCampData(this IServiceCollection services)
    {
        services.AddScoped<ICampRepository, CampRepository>();
        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IParticipantRepository, ParticipantRepository>();
        services.AddScoped<IStaffAssignmentRepository, StaffAssignmentRepository>();
        services.AddScoped<IActivityRepository, ActivityRepository>();
        services.AddScoped<IUserSnapshotRepository, UserSnapshotRepository>();
        services.AddScoped<ICampInviteCodeRepository, CampInviteCodeRepository>();
        services.AddScoped<ICampJoinRequestRepository, CampJoinRequestRepository>();

        return services;
    }
}
