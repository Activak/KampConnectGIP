// Organisatie (tenant) uit het subdomein halen: activak.staging.kampconnect.be → "activak".
// Werkt ook voor productie (activak.kampconnect.be). Lokaal (localhost) is er nooit een slug.

/** Subdomeinen die van het platform zelf zijn en dus nooit een organisatie. */
const RESERVED = new Set(["app", "api", "auth", "lab", "www", "admin", "staging", "mail"]);

const SLUG = /^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/;

/** De slug van de organisatie uit het huidige adres, of null op app./localhost/IP. */
export function getTenantSlugFromHost(hostname: string = window.location.hostname): string | null {
    const labels = hostname.toLowerCase().split(".");
    if (labels.length < 3) return null;                         // kampconnect.be, localhost
    if (/^\d+$/.test(labels[labels.length - 1])) return null;   // IP-adres
    const first = labels[0];
    if (RESERVED.has(first) || !SLUG.test(first)) return null;
    return first;
}

/** Het domein waaronder organisaties hangen, afgeleid van het huidige adres (bv. "staging.kampconnect.be"). */
function tenantBaseDomain(hostname: string = window.location.hostname): string | null {
    const labels = hostname.toLowerCase().split(".");
    if (labels.length < 3 || /^\d+$/.test(labels[labels.length - 1])) return null;
    return labels.slice(1).join(".");
}

/**
 * Adres van het platform zelf (app.…), ook als de app op een organisatie-subdomein draait.
 * Voor links naar ouders (QR-code): die zijn nog geen lid, dus inloggen zonder organisatie.
 */
export function platformOrigin(): string {
    const base = tenantBaseDomain();
    if (!getTenantSlugFromHost() || !base) return window.location.origin;
    const port = window.location.port ? `:${window.location.port}` : "";
    return `${window.location.protocol}//app.${base}${port}`;
}

/**
 * Staan subdomeinen per organisatie aan? Pas aanzetten (VITE_TENANT_SUBDOMAINS=true) als Identity
 * de redirect-URI's per subdomein kent en de "tenant"-parameter (slug) begrijpt.
 */
export const tenantSubdomainsEnabled = import.meta.env.VITE_TENANT_SUBDOMAINS === "true";

/** Volledige URL van een organisatie, bv. https://activak.staging.kampconnect.be/ (null als het niet kan). */
export function urlForTenant(slug: string | null | undefined, path = "/"): string | null {
    if (!slug || !tenantSubdomainsEnabled) return null;
    const base = tenantBaseDomain();
    if (!base) return null;
    const port = window.location.port ? `:${window.location.port}` : "";
    return `${window.location.protocol}//${slug}.${base}${port}${path}`;
}
