using System;
using KampConnect.Identity.Business.Contracts.ClassTypes;

namespace KampConnect.Identity.Business.Contracts.Interfaces;

public interface ITenantMembershipService
{
    Task<MembershipResult> AddOwnerAsync(int tenantId, Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Geeft een ouder de rol guardian binnen een organisatie (na goedkeuring van een kampaanvraag).
    /// Idempotent: heeft de gebruiker de rol al, dan verandert er niets.
    /// </summary>
    Task<MembershipResult> AddGuardianAsync(int tenantId, Guid userId, CancellationToken ct = default);

    Task<TenantsResult> GetTenantsForUserAsync(Guid userId, CancellationToken ct = default);

    Task<TenantsResult> AddTenant(int tenantId, string tenantName, string tenantSlug, CancellationToken ct = default);

    /// <summary>Tenant-id bij een slug (subdomein), of null als die organisatie niet bestaat.</summary>
    Task<int?> ResolveTenantIdBySlugAsync(string slug, CancellationToken ct = default);

    /// <summary>Slugs van alle gekende organisaties.</summary>
    Task<List<string>> GetAllTenantSlugsAsync(CancellationToken ct = default);
}
