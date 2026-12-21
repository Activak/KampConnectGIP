import { useEffect, useRef, useState } from "react";
import { QRCodeSVG } from "qrcode.react";
import { createInviteCode, revokeInviteCode } from "../../api/campApi";
import { ApiError } from "../../api/apiError";
import type { Camp, InviteCode } from "../../api/types";
import { plural } from "../../utils/campFormat";
import { platformOrigin } from "../../auth/tenantHost";
import "../../components/ConfirmDialog.css";
import "./InviteCodeDialog.css";

interface InviteCodeDialogProps {
    camp: Camp;
    accessToken: string;
    /** Alle codes van het kamp (zoals de backend ze teruggeeft) */
    codes: InviteCode[];
    onCodesChange: (codes: InviteCode[]) => void;
    onClose: () => void;
}

/** Een actie die de huidige code ongeldig maakt en dus eerst bevestigd wordt. */
type PendingAction = "regenerate" | "revoke";

const dateFormat = new Intl.DateTimeFormat("nl-BE", { day: "numeric", month: "short", year: "numeric" });

/** Link in de QR-code: altijd op app.… (ouders zijn nog geen lid van de organisatie). */
function joinUrl(code: string): string {
    return `${platformOrigin()}/join/${code}`;
}

/** "K7RM4QXP" → "K7RM 4QXP": makkelijker voor te lezen en over te typen. */
function formatCode(code: string): string {
    return code.replace(/(.{4})(?=.)/g, "$1 ");
}

function errorText(error: unknown): string {
    if (error instanceof ApiError) {
        if (error.status === 409) return "Voor een afgelopen of gearchiveerd kamp kun je geen code meer aanmaken.";
        return Object.values(error.errors).flat().join(", ") || error.title || error.message;
    }
    return error instanceof Error ? error.message : String(error);
}

/** Oudercode van een kamp: QR-code, link kopiëren, vernieuwen en intrekken. */
const InviteCodeDialog = ({ camp, accessToken, codes, onCodesChange, onClose }: InviteCodeDialogProps) => {
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string | null>(null);
    const [pending, setPending] = useState<PendingAction | null>(null);
    const [copied, setCopied] = useState(false);
    const qrRef = useRef<SVGSVGElement>(null);

    const activeCode = codes.find(c => c.purpose === "guardian" && c.isActive) ?? null;

    // Escape sluit (niet tijdens het bezig zijn)
    useEffect(() => {
        const onKey = (event: KeyboardEvent) => {
            if (event.key === "Escape" && !busy) onClose();
        };
        document.addEventListener("keydown", onKey);
        return () => document.removeEventListener("keydown", onKey);
    }, [busy, onClose]);

    // Vervangt of voegt een code toe in de lijst (nieuwste eerst, zoals de backend)
    const upsert = (list: InviteCode[], code: InviteCode) =>
        [code, ...list.filter(c => c.inviteCodeId !== code.inviteCodeId)];

    const create = async () => {
        setBusy(true);
        setError(null);
        try {
            const created = await createInviteCode(accessToken, camp.campId, { purpose: "guardian" });
            // De backend trok de vorige oudercode in: lokaal hetzelfde doen
            const revokedAt = created.createdAt;
            const others = codes.map(c => c.purpose === "guardian" && c.revokedAt === null
                ? { ...c, revokedAt, isActive: false }
                : c);
            onCodesChange(upsert(others, created));
            setPending(null);
        } catch (e) {
            setError(errorText(e));
        } finally {
            setBusy(false);
        }
    };

    const revoke = async () => {
        if (!activeCode) return;
        setBusy(true);
        setError(null);
        try {
            const revoked = await revokeInviteCode(accessToken, camp.campId, activeCode.inviteCodeId);
            onCodesChange(codes.map(c => c.inviteCodeId === revoked.inviteCodeId ? revoked : c));
            setPending(null);
        } catch (e) {
            setError(errorText(e));
        } finally {
            setBusy(false);
        }
    };

    const copyLink = async () => {
        if (!activeCode) return;
        try {
            await navigator.clipboard.writeText(joinUrl(activeCode.code));
            setCopied(true);
            window.setTimeout(() => setCopied(false), 2000);
        } catch {
            setError("Kopiëren lukte niet. Selecteer de link en kopieer hem zelf.");
        }
    };

    // SVG blijft scherp bij het printen (affiche, brief)
    const downloadQr = () => {
        if (!activeCode || !qrRef.current) return;
        const svg = new XMLSerializer().serializeToString(qrRef.current);
        const url = URL.createObjectURL(new Blob([svg], { type: "image/svg+xml" }));
        const link = document.createElement("a");
        link.href = url;
        link.download = `kampcode-${activeCode.code}.svg`;
        link.click();
        URL.revokeObjectURL(url);
    };

    return (
        <div className="dialog-scrim" onClick={() => { if (!busy) onClose(); }}>
            <div className="dialog" role="dialog" aria-modal="true" aria-labelledby="invite-dialog-title" onClick={e => e.stopPropagation()}>
                <div className="dialog-head">
                    <h2 id="invite-dialog-title">Uitnodigingscode voor ouders</h2>
                    <p>
                        Deel de QR-code of de link, bv. in de inschrijvingsmail of de WhatsApp-groep.
                        Ouders schrijven hun kind zelf in; daarna keur jij de aanvraag goed.
                    </p>
                </div>

                {activeCode ? (
                    <div className="invite-code">
                        <QRCodeSVG ref={qrRef} value={joinUrl(activeCode.code)} size={168} marginSize={2}
                            title={`QR-code voor ${camp.name}`} className="invite-qr" />
                        <div className="invite-code-text">
                            <span className="invite-code-label">Code</span>
                            <span className="invite-code-value" aria-label={activeCode.code.split("").join(" ")}>
                                {formatCode(activeCode.code)}
                            </span>
                            <span className="invite-code-meta">
                                Geldig tot {dateFormat.format(new Date(activeCode.expiresAt))}
                                {" · "}
                                {activeCode.useCount === 0 ? "nog niet gebruikt" : `${plural(activeCode.useCount, "keer", "keer")} gebruikt`}
                            </span>
                            <a className="invite-code-link" href={joinUrl(activeCode.code)} target="_blank" rel="noreferrer">
                                {joinUrl(activeCode.code)}
                            </a>
                            <div className="invite-code-actions">
                                <button type="button" className="btn btn-soft btn-sm" onClick={copyLink} disabled={busy}>
                                    {copied ? "Gekopieerd" : "Link kopiëren"}
                                </button>
                                <button type="button" className="btn btn-soft btn-sm" onClick={downloadQr} disabled={busy}>
                                    QR downloaden
                                </button>
                            </div>
                        </div>
                    </div>
                ) : (
                    <div className="invite-empty">
                        <p>Dit kamp heeft nog geen actieve oudercode.</p>
                        <button type="button" className="btn btn-primary" onClick={create} disabled={busy}>
                            {busy ? "Code aanmaken…" : "Code aanmaken"}
                        </button>
                    </div>
                )}

                {!camp.isPublished && (
                    <p className="invite-note">Ouders kunnen de code pas gebruiken zodra het kamp gepubliceerd is.</p>
                )}

                {pending && activeCode && (
                    <div className="invite-confirm" role="alert">
                        <p>
                            {pending === "regenerate"
                                ? "Er komt een nieuwe code. De huidige QR-code en link werken daarna niet meer."
                                : "De huidige QR-code en link werken daarna niet meer."}
                            {" "}Ouders die al een aanvraag deden, blijven die houden.
                        </p>
                        <div className="invite-confirm-actions">
                            <button type="button" className="btn btn-ghost btn-sm" onClick={() => setPending(null)} disabled={busy}>Annuleren</button>
                            <button type="button" className="btn btn-primary btn-sm" disabled={busy}
                                onClick={pending === "regenerate" ? create : revoke}>
                                {busy ? "Bezig…" : pending === "regenerate" ? "Nieuwe code maken" : "Code intrekken"}
                            </button>
                        </div>
                    </div>
                )}

                {error && <div className="alert dialog-error" role="alert">{error}</div>}

                <div className="dialog-actions">
                    {activeCode && !pending && (
                        <>
                            <button type="button" className="btn btn-ghost invite-revoke" onClick={() => setPending("revoke")} disabled={busy}>
                                Intrekken
                            </button>
                            <button type="button" className="btn btn-soft" onClick={() => setPending("regenerate")} disabled={busy}>
                                Nieuwe code
                            </button>
                        </>
                    )}
                    <button type="button" className="btn btn-primary" onClick={onClose} disabled={busy}>Sluiten</button>
                </div>
            </div>
        </div>
    );
};

export default InviteCodeDialog;
