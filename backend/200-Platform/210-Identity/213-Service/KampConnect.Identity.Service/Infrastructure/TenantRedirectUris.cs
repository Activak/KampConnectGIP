using KampConnect.Identity.Business.Contracts.ClassTypes;
using KampConnect.Identity.Business.Contracts.Interfaces;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;

namespace KampConnect.Identity.Service.Infrastructure;

/// <summary>
/// Organisaties op hun eigen subdomein (activak.staging.kampconnect.be): OpenIddict aanvaardt
/// enkel exact geregistreerde redirect-URI's (geen wildcard). Deze klasse zet per organisatie
/// {adres}/signin-oidc en {adres}/signout-callback-oidc bij de webapp-client.
/// <para>
/// Uit zolang <see cref="KampConnectIdentitySettings.TenantSubdomainUrl"/> leeg is.
/// </para>
/// </summary>
public class TenantRedirectUriRegistrar(
    IOpenIddictApplicationManager applicationManager,
    ITenantMembershipService tenantMembershipService,
    IOptions<KampConnectIdentitySettings> options,
    ILogger<TenantRedirectUriRegistrar> logger)
{
    private readonly KampConnectIdentitySettings _settings = options.Value;

    public bool Enabled => !string.IsNullOrWhiteSpace(_settings.TenantSubdomainUrl);

    /// <summary>Redirect-URI's voor één nieuwe organisatie toevoegen (bij TenantCreated).</summary>
    public Task EnsureForTenantAsync(string slug, CancellationToken ct = default) =>
        EnsureAsync(new[] { slug }, ct);

    /// <summary>Alle gekende organisaties (bij het opstarten: de setup-job overschrijft de client).</summary>
    public async Task EnsureForAllTenantsAsync(CancellationToken ct = default)
    {
        if (!Enabled) return;
        await EnsureAsync(await tenantMembershipService.GetAllTenantSlugsAsync(ct), ct);
    }

    private async Task EnsureAsync(IEnumerable<string> slugs, CancellationToken ct)
    {
        if (!Enabled) return;

        var clientId = _settings.TenantSubdomainClientId;
        var application = await applicationManager.FindByClientIdAsync(clientId, ct);
        if (application is null)
        {
            logger.LogWarning("Client {ClientId} niet gevonden: geen redirect-URI's per organisatie geregistreerd", clientId);
            return;
        }

        var descriptor = new OpenIddictApplicationDescriptor();
        await applicationManager.PopulateAsync(descriptor, application, ct);

        var added = 0;
        foreach (var slug in slugs.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim().ToLowerInvariant()).Distinct())
        {
            var baseUrl = string.Format(_settings.TenantSubdomainUrl!, slug).TrimEnd('/');
            if (descriptor.RedirectUris.Add(new Uri($"{baseUrl}/signin-oidc"))) added++;
            if (descriptor.PostLogoutRedirectUris.Add(new Uri($"{baseUrl}/signout-callback-oidc"))) added++;
        }

        if (added == 0) return;
        await applicationManager.UpdateAsync(application, descriptor, ct);
        logger.LogInformation("{Count} redirect-URI's voor organisatie-subdomeinen toegevoegd aan {ClientId}", added, clientId);
    }
}

/// <summary>
/// Vult bij het opstarten de redirect-URI's per organisatie aan. Nodig omdat de setup-job
/// (ClientRegistration) de client bij elke deploy opnieuw schrijft met enkel de URI's uit de config.
/// </summary>
public class TenantRedirectUriSync(IServiceScopeFactory scopeFactory, ILogger<TenantRedirectUriSync> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Een paar pogingen: bij een deploy kan de database nog even onbereikbaar zijn.
        for (var attempt = 1; attempt <= 5 && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var registrar = scope.ServiceProvider.GetRequiredService<TenantRedirectUriRegistrar>();
                await registrar.EnsureForAllTenantsAsync(stoppingToken);
                return;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning("Redirect-URI's per organisatie aanvullen mislukt (poging {Attempt}): {Error}", attempt, e.Message);
                await Task.Delay(TimeSpan.FromSeconds(10 * attempt), stoppingToken);
            }
        }
    }
}
