import { useEffect, useState } from "react";
import { Link, useLocation } from "react-router";
import { dashboardLinks } from "../config";
import LanguageSelect from "./LanguageSelect";
import StartButton from "./StartButton";
import { MenuIcon } from "./Icons";
import "./Navbar.css";

const sections = [
    { hash: "#features", label: "Features" },
    { hash: "#rollen", label: "Rollen" },
    { hash: "#prijzen", label: "Prijzen" },
    { hash: "#faq", label: "FAQ" },
];

/** "Navbar (web)" uit Figma. Op kleine schermen klapt het menu in achter een menuknop. */
const Navbar = () => {
    const location = useLocation();
    // Het menu is open "voor" één locatie: na navigeren verandert location.key en sluit het vanzelf.
    const [openFor, setOpenFor] = useState<string | null>(null);
    const open = openFor === location.key;
    const [scrolled, setScrolled] = useState(false);

    useEffect(() => {
        const onScroll = () => setScrolled(window.scrollY > 8);
        window.addEventListener("scroll", onScroll, { passive: true });
        return () => window.removeEventListener("scroll", onScroll);
    }, []);

    return (
        <header className={`navbar ${scrolled || open ? "is-scrolled" : ""}`}>
            <div className="container navbar__inner">
                <Link to="/" className="navbar__logo" aria-label="KampConnect – naar de startpagina">
                    <img src="/LogoWide.png" alt="KampConnect" width={308} height={100} />
                </Link>

                <button
                    type="button"
                    className="navbar__toggle"
                    aria-expanded={open}
                    aria-controls="hoofdmenu"
                    onClick={() => setOpenFor(open ? null : location.key)}
                >
                    <MenuIcon open={open} />
                    <span className="visually-hidden">{open ? "Menu sluiten" : "Menu openen"}</span>
                </button>

                <div id="hoofdmenu" className={`navbar__menu ${open ? "is-open" : ""}`}>
                    <nav aria-label="Hoofdmenu">
                        <ul className="navbar__links">
                            {sections.map(s => (
                                <li key={s.hash}>
                                    <Link to={{ pathname: "/", hash: s.hash }}>{s.label}</Link>
                                </li>
                            ))}
                            <li>
                                <a href={dashboardLinks.signIn}>Aanmelden</a>
                            </li>
                        </ul>
                    </nav>
                    <div className="navbar__actions">
                        <LanguageSelect />
                        <StartButton />
                    </div>
                </div>
            </div>
        </header>
    );
};

export default Navbar;
