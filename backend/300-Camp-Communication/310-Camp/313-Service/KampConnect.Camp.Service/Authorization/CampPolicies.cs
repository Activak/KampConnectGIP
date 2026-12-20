using KampConnect.Shared.Contracts.Authorization;

namespace KampConnect.Camp.Service.Authorization;

/// <summary>
/// Policies van de Camp-service. Beide vereisen een tenant in het token.
/// <para>CampReader: ouders en leiding (lezen). CampStaff: leiding en organisatiebeheerders (wijzigen).</para>
/// </summary>
public static class CampPolicies
{
    public const string CampReader = "CampReader";

    public const string CampStaff = "CampStaff";

    // Rollen met beheerrechten over de kampen van een organisatie
    public static readonly string[] StaffRoles = [RoleCodes.Staff, RoleCodes.TenantAdmin];

    public static readonly string[] ReaderRoles = [RoleCodes.Guardian, RoleCodes.Staff, RoleCodes.TenantAdmin];

    public static IServiceCollection AddCampPolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(CampReader, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(KampConnectClaimTypes.TenantId);
                policy.RequireClaim(KampConnectClaimTypes.Roles, ReaderRoles);
            });
            options.AddPolicy(CampStaff, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(KampConnectClaimTypes.TenantId);
                policy.RequireClaim(KampConnectClaimTypes.Roles, StaffRoles);
            });
        });

        return services;
    }
}
