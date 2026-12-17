using System;
using System.Collections.Generic;
using System.Text;
using KampConnect.Identity.Data.Entity.Tenant;

namespace KampConnect.Identity.Data.Interface.Repository;

public interface ITenantSnapshotRepository
{
    Task<List<TenantSnapshot>> GetTenantsByIdAsync(List<int> tenantIds, CancellationToken ct = default);

    Task<TenantSnapshot?> AddAsync(TenantSnapshot tenantSnapshot, CancellationToken ct = default);

    /// <summary>Organisatie op slug (hoofdletterongevoelig), bv. "activak" uit activak.kampconnect.be.</summary>
    Task<TenantSnapshot?> GetBySlugAsync(string slug, CancellationToken ct = default);

    /// <summary>Alle gekende organisaties (o.a. om redirect-URI's per subdomein te registreren).</summary>
    Task<List<TenantSnapshot>> GetAllAsync(CancellationToken ct = default);
}
