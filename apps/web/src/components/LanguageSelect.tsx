import { useId, useState } from "react";

/** Elke taal staat in haar eigen taal, zodat een anderstalige bezoeker ze herkent. */
const languages = [
    { code: "nl", label: "Nederlands", available: true },
    { code: "fr", label: "Français (bientôt)", available: false },
    { code: "en", label: "English (coming soon)", available: false },
];

/**
 * Taalkeuze ("Language / Dropdown" uit Figma), als native select:
 * toetsenbord, screenreader en het mobiele keuzewiel werken zo vanzelf.
 * Enkel Nederlands is beschikbaar; de andere talen staan uitgeschakeld klaar.
 */
const LanguageSelect = ({ className = "" }: { className?: string }) => {
    const id = useId();
    const [language, setLanguage] = useState("nl");

    return (
        <div className={`language-select ${className}`}>
            <label htmlFor={id} className="visually-hidden">Taal</label>
            <svg className="language-select__globe" width="20" height="20" viewBox="0 0 24 24" fill="none" aria-hidden="true">
                <circle cx="12" cy="12" r="9" stroke="currentColor" strokeWidth="1.8" />
                <path d="M3 12h18M12 3c2.5 2.6 3.8 5.6 3.8 9s-1.3 6.4-3.8 9c-2.5-2.6-3.8-5.6-3.8-9S9.5 5.6 12 3z" stroke="currentColor" strokeWidth="1.8" strokeLinejoin="round" />
            </svg>
            <select id={id} value={language} onChange={e => setLanguage(e.target.value)}>
                {languages.map(l => (
                    <option key={l.code} value={l.code} disabled={!l.available} lang={l.code}>
                        {l.label}
                    </option>
                ))}
            </select>
            <img className="language-select__chevron" src="/collapsed-arrow.svg" alt="" width={20} height={20} />
        </div>
    );
};

export default LanguageSelect;
