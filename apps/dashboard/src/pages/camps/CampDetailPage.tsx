import { useCallback, useEffect, useState } from "react";
import { Link, useParams } from "react-router";
import { useAuth } from "react-oidc-context";
import { getCamp, getGroups, getInviteCodes, getJoinRequests, getParticipants, getStaff, publishCamp, updateCampStatus } from "../../api/campApi";
import { ApiError } from "../../api/apiError";
import type { Camp, CampStatus, Group, InviteCode, JoinRequest, Participant, StaffAssignment } from "../../api/types";
import { usePageHeader } from "../../layouts/pageHeader";
import ConfirmDialog, { type ConfirmItem } from "../../components/ConfirmDialog";
import { formatAges, formatPeriod, getDisplayStatus, groupColors, numberInWords, plural } from "../../utils/campFormat";
import tentIcon from "../../assets/icons/tent-24.svg";
import archiveIcon from "../../assets/icons/archive.svg";
import checkboxChecked from "../../assets/icons/checkbox-checked.svg";
import checkIcon from "../../assets/icons/check.svg";
import sendIcon from "../../assets/icons/send.svg";
import eyeIcon from "../../assets/icons/eye.svg";
import lockIcon from "../../assets/icons/lock.svg";
import CampStatusBadge from "./CampStatusBadge";
import InviteCodeDialog from "./InviteCodeDialog";
import JoinRequestsPanel from "./JoinRequestsPanel";
import "./CampDetailPage.css";

interface CampData {
    camp: Camp;
    groups: Group[];
    /** null = niet geladen (bv. geen rechten), dan tonen we geen aantal */
    participants: Participant[] | null;
    staff: StaffAssignment[] | null;
    inviteCodes: InviteCode[] | null;
    /** Openstaande aanvragen van ouders (null = niet geladen) */
    joinRequests: JoinRequest[] | null;
}

/** Een statuswijziging die eerst bevestigd moet worden. */
type PendingAction = "publish" | "start" | "close" | "archive";

function errorText(error: unknown): string {
    if (error instanceof ApiError) {
        return Object.values(error.errors).flat().join(", ") || error.title || error.message;
    }
    return error instanceof Error ? error.message : String(error);
}

/** "W-Camp-Detail" (en "W-Camp-Closed" voor afgelopen/gearchiveerde kampen) uit Figma. */
const CampDetailPage = () => {
    const { campId = "" } = useParams();
    const auth = useAuth();
    const accessToken = auth.user?.access_token;

    const [data, setData] = useState<CampData | null>(null);
    const [loading, setLoading] = useState(true);
    const [loadError, setLoadError] = useState<ApiError | Error | null>(null);
    const [pending, setPending] = useState<PendingAction | null>(null);
    const [busy, setBusy] = useState(false);
    const [actionError, setActionError] = useState<string | null>(null);
    const [inviteOpen, setInviteOpen] = useState(false);

    const camp = data?.camp;
    usePageHeader(
        camp?.name ?? (loading ? "Kamp laden…" : "Kamp"),
        camp ? [formatPeriod(camp.startDate, camp.endDate), camp.location].filter(Boolean).join(" · ") : undefined);

    useEffect(() => {
        if (!accessToken || !campId) return;
        let cancelled = false;

        // Kamp en groepen zijn nodig; deelnemers, leiding en codes zijn extra (bij een fout: niet tonen).
        Promise.all([
            getCamp(accessToken, campId),
            getGroups(accessToken, campId),
            getParticipants(accessToken, campId).catch(() => null),
            getStaff(accessToken, campId).catch(() => null),
            getInviteCodes(accessToken, campId).catch(() => null),
            getJoinRequests(accessToken, campId).catch(() => null)
        ]).then(([camp, groups, participants, staff, inviteCodes, joinRequests]) => {
            if (!cancelled) setData({ camp, groups, participants, staff, inviteCodes, joinRequests });
        }).catch(error => {
            if (!cancelled) setLoadError(error instanceof Error ? error : new Error(String(error)));
        }).finally(() => {
            if (!cancelled) setLoading(false);
        });

        return () => { cancelled = true; };
    }, [accessToken, campId]);

    const closeInviteDialog = useCallback(() => setInviteOpen(false), []);

    const setInviteCodes = useCallback((inviteCodes: InviteCode[]) => {
        setData(current => current && { ...current, inviteCodes });
    }, []);

    // Behandelde aanvraag uit de lijst; na goedkeuren de deelnemers opnieuw laden (aantallen per groep)
    const onJoinRequestDecided = useCallback((decided: JoinRequest) => {
        setData(current => current && {
            ...current,
            joinRequests: current.joinRequests?.filter(r => r.joinRequestId !== decided.joinRequestId) ?? null
        });
        if (decided.status === "approved" && accessToken) {
            getParticipants(accessToken, campId)
                .then(participants => setData(current => current && { ...current, participants }))
                .catch(() => { /* aantallen blijven dan even oud */ });
        }
    }, [accessToken, campId]);

    const closeDialog = useCallback(() => {
        setPending(null);
        setActionError(null);
    }, []);

    const confirmAction = async () => {
        if (!accessToken || !camp || !pending) return;
        setBusy(true);
        setActionError(null);
        try {
            const nextStatus: Record<Exclude<PendingAction, "publish">, CampStatus> = {
                start: "active",
                close: "passed",
                archive: "archived"
            };
            const updated = pending === "publish"
                ? await publishCamp(accessToken, camp.campId)
                : await updateCampStatus(accessToken, camp.campId, nextStatus[pending]);

            setData(current => current && { ...current, camp: updated });
            setPending(null);
        } catch (error) {
            setActionError(errorText(error));
        } finally {
            setBusy(false);
        }
    };

    if (loading) {
        return <div className="card"><p className="empty-state">Kamp laden…</p></div>;
    }

    if (loadError || !data || !camp) {
        const notFound = loadError instanceof ApiError && loadError.status === 404;
        return (
            <div className="card detail-missing">
                <p className="empty-state">
                    {notFound ? "Dit kamp bestaat niet (meer) of hoort bij een andere organisatie." : `Het kamp kon niet geladen worden: ${loadError?.message}`}
                </p>
                <Link className="btn btn-ghost" to="/camps">Terug naar kampen</Link>
            </div>
        );
    }

    const { groups, participants, staff, inviteCodes, joinRequests } = data;
    const status = getDisplayStatus(camp);
    const isFinished = camp.status === "passed" || camp.status === "archived";

    // Kop: "21 deelnemers · 9 begeleiders · 4 groepen" (enkel wat we konden laden)
    const meta = [
        participants && plural(participants.length, "deelnemer", "deelnemers"),
        staff && plural(staff.length, "begeleider", "begeleiders"),
        plural(groups.length, "groep", "groepen")
    ].filter(Boolean).join(" · ");

    // Rechts per groep: deelnemers, of begeleiders als een groep enkel leiding heeft (zoals het animatorenteam)
    const groupCount = (group: Group) => {
        const kids = participants?.filter(p => p.groupId === group.groupId).length ?? 0;
        const leaders = staff?.filter(s => s.groupId === group.groupId).length ?? 0;
        if (kids === 0 && leaders > 0) return plural(leaders, "begeleider", "begeleiders");
        return participants ? plural(kids, "deelnemer", "deelnemers") : null;
    };

    // "Nog te doen": afgevinkt wat het kamp al heeft. Uitnodigen = er is een actieve oudercode.
    const tasks = [
        { label: "Kampdetails invullen", done: true },
        { label: "Groepen samenstellen", done: groups.length > 0 },
        { label: "Deelnemers importeren", done: (participants?.length ?? 0) > 0 },
        { label: "Kamp publiceren", done: camp.isPublished },
        { label: "Uitnodigingen versturen", done: inviteCodes?.some(c => c.purpose === "guardian" && c.isActive) ?? false }
    ].map(task => isFinished ? { ...task, done: true } : task);

    const groupChats = groups.length === 0
        ? "Er zijn nog geen groepschats"
        : groups.length === 1 ? "De groepschat gaat open" : `De ${numberInWords(groups.length)} groepschats gaan open`;

    const dialogs: Record<PendingAction, { title: string; description: string; confirmLabel: string; items?: ConfirmItem[] }> = {
        publish: {
            title: "Dit kamp publiceren?",
            description: "Vanaf dan kun je uitnodigingen versturen en zien deelnemers het kamp in hun app.",
            confirmLabel: "Publiceren",
            items: [
                { icon: checkIcon, text: groupChats },
                { icon: sendIcon, text: "Uitnodigingscodes worden geldig" },
                { icon: eyeIcon, text: "Ouders zien het kamp in hun app" },
                { icon: lockIcon, text: "Datums aanpassen kan daarna nog, groepen niet meer", muted: true }
            ]
        },
        start: {
            title: "Kamp starten?",
            description: "Het kamp krijgt de status Actief. Terugzetten naar Concept kan daarna niet meer.",
            confirmLabel: "Kamp starten"
        },
        close: {
            title: "Kamp afsluiten?",
            description: "De chats worden alleen-lezen en openstaande uitnodigingscodes vervallen. Dit kan niet ongedaan gemaakt worden.",
            confirmLabel: "Kamp afsluiten"
        },
        archive: {
            title: "Kamp archiveren?",
            description: "Het kamp verschijnt dan onder Gearchiveerd. Dit kan niet ongedaan gemaakt worden.",
            confirmLabel: "Archiveren"
        }
    };

    return (
        <>
            {isFinished && (
                <div className="detail-banner">
                    <img src={archiveIcon} width={24} height={24} alt="" aria-hidden="true" />
                    <div className="detail-banner-text">
                        <p className="detail-banner-title">{camp.status === "archived" ? "Dit kamp is gearchiveerd" : "Dit kamp is afgelopen"}</p>
                        <p className="detail-banner-sub">De chats zijn alleen-lezen en openstaande uitnodigingscodes zijn vervallen.</p>
                    </div>
                    {camp.status === "passed" && (
                        <button type="button" className="btn btn-soft" onClick={() => setPending("archive")}>Archiveren</button>
                    )}
                </div>
            )}

            <div className="card detail-head">
                <span className="detail-head-icon">
                    <img src={tentIcon} width={24} height={24} alt="" aria-hidden="true" />
                </span>
                <div className="detail-head-text">
                    <h2>{camp.name}</h2>
                    <div className="detail-head-meta">
                        <CampStatusBadge status={status} />
                        <span>{meta}</span>
                    </div>
                </div>
                {isFinished ? (
                    // Verslag bestaat nog niet in de backend
                    <button type="button" className="btn btn-soft" disabled title="Binnenkort">Verslag downloaden</button>
                ) : (
                    <>
                        {/* Zonder codes geladen (bv. geen rechten) geen knop */}
                        {inviteCodes && (
                            <button type="button" className="btn btn-soft" onClick={() => setInviteOpen(true)}>
                                {inviteCodes.some(c => c.purpose === "guardian" && c.isActive) ? "Uitnodigingscode" : "Uitnodigingscodes genereren"}
                            </button>
                        )}
                        {!camp.isPublished && (
                            <button type="button" className="btn btn-primary" onClick={() => setPending("publish")}>Publiceren</button>
                        )}
                        {camp.isPublished && camp.status === "concept" && (
                            <button type="button" className="btn btn-primary" onClick={() => setPending("start")}>Kamp starten</button>
                        )}
                        {camp.status === "active" && (
                            <button type="button" className="btn btn-primary" onClick={() => setPending("close")}>Kamp afsluiten</button>
                        )}
                    </>
                )}
            </div>

            <div className="detail-columns">
                <div className="card detail-panel detail-groups">
                    <div className="detail-panel-head">
                        <h2>Groepen</h2>
                        <p>Elke groep heeft een eigen groepschat.</p>
                    </div>
                    {groups.length === 0 && (
                        <>
                            <div className="card-divider" />
                            <p className="empty-state">Dit kamp heeft nog geen groepen.</p>
                        </>
                    )}
                    {groups.map((group, index) => (
                        <div key={group.groupId}>
                            <div className="card-divider" />
                            <div className="detail-group">
                                <span className="group-dot" style={{ background: groupColors[index % groupColors.length] }} />
                                <span className="detail-group-text">
                                    <span className="detail-group-name">{group.name}</span>
                                    <span className="detail-group-ages">{formatAges(group.ageMin, group.ageMax)}</span>
                                </span>
                                <span className="detail-group-count">{groupCount(group)}</span>
                            </div>
                        </div>
                    ))}
                </div>

                <div className="card detail-panel detail-tasks">
                    <div className="detail-panel-head">
                        <h2>{isFinished ? "Afgerond" : "Nog te doen"}</h2>
                    </div>
                    <ul>
                        {tasks.map(task => (
                            <li key={task.label} className={task.done ? "is-done" : undefined}>
                                {task.done
                                    ? <img className="task-check" src={checkboxChecked} width={20} height={20} alt="" aria-hidden="true" />
                                    : <span className="task-box" aria-hidden="true" />}
                                <span>{task.label}</span>
                                <span className="visually-hidden">{task.done ? " (klaar)" : " (nog te doen)"}</span>
                            </li>
                        ))}
                    </ul>
                </div>
            </div>

            {accessToken && joinRequests && joinRequests.length > 0 && (
                <JoinRequestsPanel campId={camp.campId} accessToken={accessToken} groups={groups}
                    requests={joinRequests} onDecided={onJoinRequestDecided} />
            )}

            {inviteOpen && accessToken && inviteCodes && (
                <InviteCodeDialog camp={camp} accessToken={accessToken} codes={inviteCodes}
                    onCodesChange={setInviteCodes} onClose={closeInviteDialog} />
            )}

            {pending && (
                <ConfirmDialog {...dialogs[pending]} busy={busy} error={actionError}
                    onConfirm={confirmAction} onCancel={closeDialog} />
            )}
        </>
    );
};

export default CampDetailPage;
