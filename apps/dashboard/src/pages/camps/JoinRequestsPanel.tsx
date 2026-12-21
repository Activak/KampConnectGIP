import { useState } from "react";
import { approveJoinRequest, rejectJoinRequest } from "../../api/campApi";
import { ApiError } from "../../api/apiError";
import type { Group, JoinRequest } from "../../api/types";
import "./JoinRequestsPanel.css";

interface JoinRequestsPanelProps {
    campId: string;
    accessToken: string;
    groups: Group[];
    /** Openstaande aanvragen */
    requests: JoinRequest[];
    /** Na goedkeuren of weigeren: de aanvraag is niet meer openstaand */
    onDecided: (request: JoinRequest) => void;
}

const dateFormat = new Intl.DateTimeFormat("nl-BE", { day: "numeric", month: "short" });

function errorText(error: unknown): string {
    if (error instanceof ApiError) {
        if (error.title === "JoinRequestAlreadyDecided") return "Deze aanvraag is al behandeld.";
        if (error.title === "CampClosed") return "Het kamp is afgelopen; aanvragen goedkeuren kan niet meer.";
        return Object.values(error.errors).flat().join(", ") || error.title || error.message;
    }
    return error instanceof Error ? error.message : String(error);
}

/** Aanvragen van ouders via de kampcode: groep kiezen en goedkeuren, of weigeren. */
const JoinRequestsPanel = ({ campId, accessToken, groups, requests, onDecided }: JoinRequestsPanelProps) => {
    // Gekozen groep per aanvraag (standaard de eerste groep)
    const [groupChoice, setGroupChoice] = useState<Record<string, string>>({});
    const [busyId, setBusyId] = useState<string | null>(null);
    const [error, setError] = useState<string | null>(null);

    const decide = async (request: JoinRequest, approve: boolean) => {
        const groupId = groupChoice[request.joinRequestId] ?? groups[0]?.groupId;
        if (approve && !groupId) return;

        setBusyId(request.joinRequestId);
        setError(null);
        try {
            const decided = approve
                ? await approveJoinRequest(accessToken, campId, request.joinRequestId, groupId)
                : await rejectJoinRequest(accessToken, campId, request.joinRequestId);
            onDecided(decided);
        } catch (e) {
            setError(errorText(e));
        } finally {
            setBusyId(null);
        }
    };

    return (
        <div className="card detail-panel join-requests">
            <div className="detail-panel-head">
                <h2>Aanvragen <span className="join-requests-count">{requests.length}</span></h2>
                <p>Ouders die zich met de uitnodigingscode aanmeldden. Na goedkeuring zit het kind in de gekozen groep.</p>
            </div>
            {groups.length === 0 && (
                <div className="alert join-requests-alert">Maak eerst een groep aan: bij het goedkeuren kies je de groep van het kind.</div>
            )}
            {error && <div className="alert join-requests-alert" role="alert">{error}</div>}
            {requests.map(request => {
                const busy = busyId === request.joinRequestId;
                return (
                    <div key={request.joinRequestId}>
                        <div className="card-divider" />
                        <div className="join-request">
                            <span className="join-request-text">
                                <span className="join-request-name">{request.childDisplayName}</span>
                                <span className="join-request-meta">Aangevraagd op {dateFormat.format(new Date(request.requestedAt))}</span>
                            </span>
                            <select className="text-input join-request-group" aria-label={`Groep voor ${request.childDisplayName}`}
                                value={groupChoice[request.joinRequestId] ?? groups[0]?.groupId ?? ""}
                                onChange={e => setGroupChoice(current => ({ ...current, [request.joinRequestId]: e.target.value }))}
                                disabled={busy || groups.length === 0}>
                                {groups.map(group => <option key={group.groupId} value={group.groupId}>{group.name}</option>)}
                            </select>
                            <button type="button" className="btn btn-ghost btn-sm" onClick={() => void decide(request, false)} disabled={busyId !== null}>
                                Weigeren
                            </button>
                            <button type="button" className="btn btn-primary btn-sm" onClick={() => void decide(request, true)}
                                disabled={busyId !== null || groups.length === 0}>
                                {busy ? "Bezig…" : "Goedkeuren"}
                            </button>
                        </div>
                    </div>
                );
            })}
        </div>
    );
};

export default JoinRequestsPanel;
