import { dashboardLinks } from "../config";

/** De groene "Gratis starten -->"-knop uit Figma. Stuurt door naar de registratie in het dashboard. */
const StartButton = ({ label = "Gratis starten", className = "" }: { label?: string; className?: string }) => (
    <a className={`btn btn--primary ${className}`} href={dashboardLinks.register}>
        {label}
        <span className="btn__arrow" aria-hidden="true">→</span>
    </a>
);

export default StartButton;
