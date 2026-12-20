import { useEffect, useRef, type ReactNode } from "react";
import "./ConfirmDialog.css";

export interface ConfirmItem {
    icon: string;
    text: string;
    /** Grijze tekst, voor een beperking i.p.v. een gevolg */
    muted?: boolean;
}

interface ConfirmDialogProps {
    title: string;
    description: string;
    items?: ConfirmItem[];
    confirmLabel: string;
    busy?: boolean;
    error?: ReactNode;
    onConfirm: () => void;
    onCancel: () => void;
}

/** Dialoog uit "W-Camp-Publish": titel, uitleg, lijst gevolgen en twee knoppen. */
const ConfirmDialog = ({ title, description, items = [], confirmLabel, busy = false, error, onConfirm, onCancel }: ConfirmDialogProps) => {
    const confirmRef = useRef<HTMLButtonElement>(null);

    // Focus op de hoofdknop; Escape sluit (niet tijdens het bezig zijn).
    useEffect(() => {
        confirmRef.current?.focus();
        const onKey = (event: KeyboardEvent) => {
            if (event.key === "Escape" && !busy) onCancel();
        };
        document.addEventListener("keydown", onKey);
        return () => document.removeEventListener("keydown", onKey);
    }, [busy, onCancel]);

    return (
        <div className="dialog-scrim" onClick={() => { if (!busy) onCancel(); }}>
            <div className="dialog" role="dialog" aria-modal="true" aria-labelledby="dialog-title" onClick={e => e.stopPropagation()}>
                <div className="dialog-head">
                    <h2 id="dialog-title">{title}</h2>
                    <p>{description}</p>
                </div>
                {items.length > 0 && (
                    <ul className="dialog-items">
                        {items.map(item => (
                            <li key={item.text} className={item.muted ? "is-muted" : undefined}>
                                <img src={item.icon} width={20} height={20} alt="" aria-hidden="true" />
                                {item.text}
                            </li>
                        ))}
                    </ul>
                )}
                {error && <div className="alert dialog-error" role="alert">{error}</div>}
                <div className="dialog-actions">
                    <button type="button" className="btn btn-ghost" disabled={busy} onClick={onCancel}>Annuleren</button>
                    <button type="button" className="btn btn-primary" ref={confirmRef} disabled={busy} onClick={onConfirm}>
                        {busy ? `${confirmLabel}…` : confirmLabel}
                    </button>
                </div>
            </div>
        </div>
    );
};

export default ConfirmDialog;
