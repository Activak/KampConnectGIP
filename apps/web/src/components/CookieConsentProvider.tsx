import { useCallback, useMemo, useState, type ReactNode } from "react";
import {
    CONSENT_STORAGE_KEY,
    COOKIE_POLICY_VERSION,
    CookieConsentContext,
    type CookieConsent,
} from "../hooks/cookieConsent";

function readStoredConsent(): CookieConsent | null {
    try {
        const raw = localStorage.getItem(CONSENT_STORAGE_KEY);
        if (!raw) return null;
        const parsed = JSON.parse(raw) as CookieConsent;
        return parsed.version === COOKIE_POLICY_VERSION ? parsed : null;
    } catch {
        return null;
    }
}

const CookieConsentProvider = ({ children }: { children: ReactNode }) => {
    const [consent, setConsent] = useState<CookieConsent | null>(readStoredConsent);
    const [isOpen, setIsOpen] = useState(() => consent === null);

    const save = useCallback((analytics: boolean) => {
        const next: CookieConsent = {
            analytics,
            decidedAt: new Date().toISOString(),
            version: COOKIE_POLICY_VERSION,
        };
        try {
            localStorage.setItem(CONSENT_STORAGE_KEY, JSON.stringify(next));
        } catch {
            // Opslag geblokkeerd (bv. privémodus): de keuze geldt dan enkel voor dit bezoek.
        }
        setConsent(next);
        setIsOpen(false);
    }, []);

    const openSettings = useCallback(() => setIsOpen(true), []);

    const value = useMemo(() => ({ consent, isOpen, save, openSettings }), [consent, isOpen, save, openSettings]);

    return <CookieConsentContext value={value}>{children}</CookieConsentContext>;
};

export default CookieConsentProvider;
