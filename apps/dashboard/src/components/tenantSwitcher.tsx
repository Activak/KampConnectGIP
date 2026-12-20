import { useAuth } from "react-oidc-context";
import { useMyTenants } from "../hooks/useMyTenants";
import { useState } from "react";
import { urlForTenant } from "../auth/tenantHost";
import chevronDown from "../assets/icons/chevron-down.svg";

/** Initialen van een organisatie: "Chiro Sint-Jan" → "CSJ" (max. 3 letters). */
function initials(name: string) {
    return name
        .split(/[\s-]+/)
        .filter(Boolean)
        .slice(0, 3)
        .map(word => word.charAt(0).toUpperCase())
        .join("");
}

/** "Org-switch row" uit Figma. De onzichtbare select erover zorgt voor het wisselen. */
const TenantSwitcher = () => {
    const auth = useAuth();
    const accessToken = auth.user?.access_token;
    const { tenants, loading, error } = useMyTenants(accessToken);
    const activeTenantId = auth.user?.profile?.tenant_id;
    const [isSwitching, setIsSwitching] = useState(false);

    const activeTenant = tenants.find(t => String(t.tenantId) === String(activeTenantId));

    const switchTenant = async (tenantId: string) => {
        if (tenantId == null || tenantId === String(activeTenantId) || isSwitching || tenantId == "") return;
        try {
            if (isSwitching) return;
            setIsSwitching(true);
            // Met subdomeinen: gewoon naar het adres van die organisatie (daar logt de app zelf in).
            const target = tenants.find(t => String(t.tenantId) === tenantId);
            const url = urlForTenant(target?.tenantSlug);
            if (url) {
                window.location.assign(url);
                return;
            }
            await auth.signinRedirect({ extraQueryParams: { tenant_id: tenantId } });
        } catch (error) {
            error = error instanceof Error ? error.message : String(error);
            console.error("Failed to switch tenant:", error); 
        } finally {
            setIsSwitching(false);
        }
    };

    const name = activeTenant?.tenantName ?? (loading ? "Laden…" : "Geen organisatie");
    const sub = error
        ? "Organisaties niet geladen"
        : `${tenants.length} ${tenants.length === 1 ? "organisatie" : "organisaties"}`;

    return (
        <div className="tenant-switcher">
            <span className="tenant-switcher-avatar" aria-hidden="true">{activeTenant ? initials(activeTenant.tenantName) : "?"}</span>
            <span className="tenant-switcher-info">
                <span className="tenant-switcher-name">{name}</span>
                <span className="tenant-switcher-sub">{sub}</span>
            </span>
            <img src={chevronDown} width={16} height={16} alt="" aria-hidden="true" />

            <select aria-label="Selecteer organisatie" value={String(activeTenantId ?? "")} disabled={tenants.length < 2 || isSwitching} onChange={e => switchTenant(e.target.value)}>
                {tenants.map(t => (
                    <option value={t.tenantId} key={t.tenantId}>
                        {t.tenantName} 
                    </option>
                ))}
            </select>
        </div>
    );
};

export default TenantSwitcher;
