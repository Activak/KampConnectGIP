import type { ReactNode } from "react";
import { Link } from "react-router";
import "./LegalPage.css";

type LegalPageProps = {
    title: string;
    /** Datum van de laatste wijziging, bv. "17 december 2026". */
    updated: string;
    children: ReactNode;
};

const legalLinks = [
    { to: "/privacy", label: "Privacybeleid" },
    { to: "/cookies", label: "Cookiebeleid" },
    { to: "/voorwaarden", label: "Algemene voorwaarden" },
    { to: "/colofon", label: "Colofon" },
];

/** Gedeelde opmaak voor de juridische pagina's: smalle leeskolom met navigatie tussen de documenten. */
const LegalPage = ({ title, updated, children }: LegalPageProps) => (
    <div className="legal container">
        <nav className="legal__nav" aria-label="Juridische documenten">
            <ul>
                {legalLinks.map(l => (
                    <li key={l.to}>
                        <Link to={l.to} aria-current={l.label === title ? "page" : undefined}>{l.label}</Link>
                    </li>
                ))}
            </ul>
        </nav>
        <article className="legal__article">
            <h1>{title}</h1>
            <p className="legal__updated">Laatst bijgewerkt op {updated}</p>
            {children}
        </article>
    </div>
);

/** Markeert een gegeven dat nog ingevuld moet worden vóór publicatie. */
export const Todo = ({ children }: { children: ReactNode }) => (
    <span className="todo" title="Nog in te vullen">[{children}]</span>
);

export default LegalPage;
