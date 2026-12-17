import { createContext, useContext } from "react";

/** De keuze van de bezoeker. Noodzakelijke opslag staat altijd aan. */
export type CookieConsent = {
    /** Statistieken (bv. bezoekersanalyse). Laad zulke scripts ENKEL als dit true is. */
    analytics: boolean;
    /** Moment van de keuze (ISO-8601), als bewijs van toestemming. */
    decidedAt: string;
    /** Versie van het cookiebeleid waarop de keuze slaat. */
    version: number;
};

export type CookieConsentState = {
    consent: CookieConsent | null;
    /** true = banner of instellingen tonen. */
    isOpen: boolean;
    save: (analytics: boolean) => void;
    openSettings: () => void;
};

/** Verhoog dit bij een wezenlijke wijziging van het cookiebeleid: iedereen krijgt de banner dan opnieuw. */
export const COOKIE_POLICY_VERSION = 1;
export const CONSENT_STORAGE_KEY = "kc-cookie-consent";

export const CookieConsentContext = createContext<CookieConsentState | null>(null);

export function useCookieConsent(): CookieConsentState {
    const ctx = useContext(CookieConsentContext);
    if (!ctx) throw new Error("useCookieConsent moet binnen <CookieConsentProvider> gebruikt worden.");
    return ctx;
}
