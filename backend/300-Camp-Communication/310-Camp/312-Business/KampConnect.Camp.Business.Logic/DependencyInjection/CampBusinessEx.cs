using KampConnect.Camp.Business.Contracts.Interfaces;
using KampConnect.Camp.Business.Logic.Implementation;

namespace Microsoft.Extensions.DependencyInjection;

public static class CampBusinessEx
{
    public static IServiceCollection AddCampBusiness(this IServiceCollection services)
    {
        services.AddScoped<ICampService, CampService>();
        services.AddScoped<IGroupService, GroupService>();
        services.AddScoped<IParticipantService, ParticipantService>();
        services.AddScoped<IStaffAssignmentService, StaffAssignmentService>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<IInviteCodeService, InviteCodeService>();
        services.AddScoped<IJoinRequestService, JoinRequestService>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
