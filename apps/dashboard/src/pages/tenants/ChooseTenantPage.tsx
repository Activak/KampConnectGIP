import type { ReactNode } from "react";
import { useAuth } from "react-oidc-context";
import { ChevronRight } from "lucide-react";
import { useMyTenants } from "../../hooks/useMyTenants";
import { urlForTenant } from "../../auth/tenantHost";
import type { Tenant } from "../../api/types";
import "./ChooseTenantPage.css";

/** Kaart in de stijl van het loginscherm, met logo, titel en ondertitel. */
const Card = ({ title, sub, children }: { title: string; sub?: string; children?: ReactNode }) => (
    <div className="choose-tenant">
        <main className="card">
            <img className="logo" src="/LogoWide.png" alt="KampConnect" />
            <h1>{title}</h1>
            {sub && <p className="sub">{sub}</p>}
            {children}
        </main>
    </div>
);

/** Inhoud van één keuze: (later) logo, naam en slug. */
const TenantContent = ({ tenant }: { tenant: Tenant }) => (
    <>
        <span className="tenant-avatar" aria-hidden="true">
            {tenant.tenantName.trim().charAt(0).toUpperCase()}
        </span>
        <span className="tenant-text">
            <span className="tenant-name">{tenant.tenantName}</span>
            {tenant.tenantSlug && <span className="tenant-slug">{tenant.tenantSlug}</span>}
        </span>
    </>
);

const ChooseTenantPage = () => {
    const auth = useAuth();
    const accessToken = auth.user?.access_token;
    const { tenants, loading, error } = useMyTenants(accessToken);
    const activeTenantId = auth.user?.profile?.tenant_id;

    if (auth.isLoading) return <Card title="Laden…" />;
    if (!accessToken) return <Card title="Niet ingelogd" sub="Log in om je organisaties te zien." />;
    if (loading) return <Card title="Organisaties laden…" />;
    if (error) return <Card title="Er ging iets mis"><div className="alert" role="alert">{error}</div></Card>;
    if (tenants.length === 0) return <Card title="Nog geen organisatie" sub="Je bent nog geen lid van een organisatie." />;

    return (
        <Card title="Kies je organisatie" sub="Met welke organisatie wil je verder?">
            <ul className="tenant-list">
                {tenants.map(t => {
                    const url = urlForTenant(t.tenantSlug);
                    return (
                        <li key={t.tenantId}>
                            {t.tenantId === activeTenantId
                                ? <div className="tenant-option is-active" aria-current="true">
                                    <TenantContent tenant={t} />
                                    <span className="tenant-badge">Actief</span>
                                  </div>
                                : url
                                    ? <a className="tenant-option" href={url}>
                                        <TenantContent tenant={t} />
                                        <ChevronRight className="tenant-chevron" size={18} aria-hidden="true" />
                                      </a>
                                    : <button className="tenant-option" type="button"
                                        onClick={() => auth.signinRedirect({ extraQueryParams: { tenant_id: t.tenantId } })}>
                                        <TenantContent tenant={t} />
                                        <ChevronRight className="tenant-chevron" size={18} aria-hidden="true" />
                                      </button>}
                        </li>
                    );
                })}
            </ul>
        </Card>
    );
};

export default ChooseTenantPage;
