import { useMemo, useState } from "react";
import { Link } from "react-router";
import { useAuth } from "react-oidc-context";
import { useCamps } from "../../hooks/useCamps";
import { useMyTenants } from "../../hooks/useMyTenants";
import { usePageHeader } from "../../layouts/pageHeader";
import { campStatusLabels, formatPeriod, getDisplayStatus, type CampDisplayStatus } from "../../utils/campFormat";
import tentIcon from "../../assets/icons/tent-24.svg";
import chevronRight from "../../assets/icons/chevron-right.svg";
import CampStatusBadge from "./CampStatusBadge";
import "./CampsPage.css";

type Filter = "all" | CampDisplayStatus;

const filters: { value: Filter; label: string }[] = [
    { value: "all", label: "Alle" },
    { value: "concept", label: campStatusLabels.concept },
    { value: "published", label: campStatusLabels.published },
    { value: "active", label: campStatusLabels.active },
    { value: "passed", label: campStatusLabels.passed },
    { value: "archived", label: campStatusLabels.archived }
];

/** "W-Camps" uit Figma: filters, knop "Nieuw kamp" en de lijst met kampen. */
const CampsPage = () => {
    const auth = useAuth();
    const accessToken = auth.user?.access_token;
    const { camps, loading, error } = useCamps(accessToken);
    const { tenants } = useMyTenants(accessToken);
    const [filter, setFilter] = useState<Filter>("all");

    const tenantName = tenants.find(t => String(t.tenantId) === String(auth.user?.profile?.tenant_id))?.tenantName;
    const countText = loading ? undefined : `${camps.length} ${camps.length === 1 ? "kamp" : "kampen"}`;
    usePageHeader("Kampen", [tenantName, countText].filter(Boolean).join(" · ") || undefined);

    const visibleCamps = useMemo(
        () => filter === "all" ? camps : camps.filter(c => getDisplayStatus(c) === filter),
        [camps, filter]);

    return (
        <>
            <div className="camps-filters" role="toolbar" aria-label="Filter op status">
                {filters.map(f => (
                    <button key={f.value} type="button"
                        className={`pill${filter === f.value ? " is-active" : ""}`}
                        aria-pressed={filter === f.value}
                        onClick={() => setFilter(f.value)}>
                        {f.label}
                    </button>
                ))}
                <span className="camps-filters-space" />
                <Link className="btn btn-primary" to="/camps/new">Nieuw kamp</Link>
            </div>

            {error && <div className="alert" role="alert">Kampen konden niet geladen worden: {error}</div>}

            {!error && (
                <div className="card camps-list">
                    {loading && <p className="empty-state">Kampen laden…</p>}
                    {!loading && visibleCamps.length === 0 && (
                        <p className="empty-state">
                            {camps.length === 0 ? "Nog geen kampen. Maak je eerste kamp aan met “Nieuw kamp”." : "Geen kampen met deze status."}
                        </p>
                    )}
                    {visibleCamps.map((camp, index) => {
                        const status = getDisplayStatus(camp);
                        return (
                            <div key={camp.campId}>
                                {index > 0 && <div className="card-divider" />}
                                <Link className="camp-row" to={`/camps/${camp.campId}`}>
                                    <span className="camp-row-icon">
                                        <img src={tentIcon} width={24} height={24} alt="" aria-hidden="true" />
                                    </span>
                                    <span className="camp-row-text">
                                        <span className="camp-row-name">{camp.name}</span>
                                        <span className="camp-row-meta">
                                            {formatPeriod(camp.startDate, camp.endDate)}
                                            {camp.location && ` · ${camp.location}`}
                                        </span>
                                    </span>
                                    <CampStatusBadge status={status} />
                                    <img src={chevronRight} width={20} height={20} alt="" aria-hidden="true" />
                                </Link>
                            </div>
                        );
                    })}
                </div>
            )}
        </>
    );
};

export default CampsPage;
