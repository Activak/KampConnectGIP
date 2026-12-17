import { useEffect, useId, useRef, useState } from "react";
import { Link } from "react-router";
import { useCookieConsent, type CookieConsent } from "../hooks/cookieConsent";
import "./CookieBanner.css";

/**
 * Cookiebanner volgens de richtlijnen van de Gegevensbeschermingsautoriteit:
 * weigeren is even makkelijk als aanvaarden, niets staat standaard aangevinkt,
 * en de keuze kan later via "Cookie-instellingen" in de footer worden aangepast.
 */
const CookieBanner = () => {
    const { consent, isOpen, save } = useCookieConsent();
    if (!isOpen) return null;
    // Bij elke keer openen een nieuw paneel, met de huidige keuze als beginwaarde.
    return <CookiePanel consent={consent} save={save} />;
};

type PanelProps = {
    consent: CookieConsent | null;
    save: (analytics: boolean) => void;
};

const CookiePanel = ({ consent, save }: PanelProps) => {
    const [analytics, setAnalytics] = useState(consent?.analytics ?? false);
    // Heropend via de footer: meteen de instellingen tonen.
    const [showDetails, setShowDetails] = useState(consent !== null);
    const titleId = useId();
    const ref = useRef<HTMLElement>(null);

    useEffect(() => {
        if (consent) ref.current?.focus();
    }, [consent]);

    return (
        <section ref={ref} tabIndex={-1} className="cookie-banner card" aria-labelledby={titleId}>
            <h2 id={titleId}>Cookies op KampConnect</h2>
            <p>
                We gebruiken enkel wat nodig is om de website te laten werken. Met jouw toestemming
                willen we ook anonieme statistieken verzamelen om de site te verbeteren.
                Lees meer in ons <Link to="/cookies">cookiebeleid</Link>.
            </p>

            {showDetails && (
                <fieldset className="cookie-banner__options">
                    <legend className="visually-hidden">Cookievoorkeuren</legend>
                    <label className="cookie-banner__option">
                        <input type="checkbox" checked disabled />
                        <span>
                            <strong>Noodzakelijk</strong>
                            <small>Altijd aan. Onthoudt bv. je cookiekeuze.</small>
                        </span>
                    </label>
                    <label className="cookie-banner__option">
                        <input type="checkbox" checked={analytics} onChange={e => setAnalytics(e.target.checked)} />
                        <span>
                            <strong>Statistieken</strong>
                            <small>Anonieme bezoekersanalyse.</small>
                        </span>
                    </label>
                </fieldset>
            )}

            <div className="cookie-banner__actions">
                {showDetails ? (
                    <button type="button" className="btn btn--primary btn--small" onClick={() => save(analytics)}>
                        Keuze opslaan
                    </button>
                ) : (
                    <button type="button" className="btn btn--light btn--small" onClick={() => setShowDetails(true)}>
                        Instellingen
                    </button>
                )}
                <button type="button" className="btn btn--light btn--small" onClick={() => save(false)}>
                    Alleen noodzakelijk
                </button>
                <button type="button" className="btn btn--light btn--small" onClick={() => save(true)}>
                    Alles accepteren
                </button>
            </div>
        </section>
    );
};

export default CookieBanner;
