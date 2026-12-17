import { Link } from "react-router";
import { dashboardLinks } from "../config";
import { useCookieConsent } from "../hooks/cookieConsent";
import "./Footer.css";

const Footer = () => {
    const { openSettings } = useCookieConsent();
    const year = new Date().getFullYear();

    return (
        <footer className="footer">
            <div className="container footer__inner">
                <div className="footer__brand">
                    <img src="/LogoWide.png" alt="KampConnect" width={185} height={60} />
                    <p>Communicatie voor kampen: chat, aankondigingen, e-mail en push op één plaats.</p>
                </div>

                <nav className="footer__col" aria-label="Product">
                    <h2>Product</h2>
                    <ul>
                        <li><Link to={{ pathname: "/", hash: "#features" }}>Features</Link></li>
                        <li><Link to={{ pathname: "/", hash: "#rollen" }}>Rollen</Link></li>
                        <li><Link to={{ pathname: "/", hash: "#prijzen" }}>Prijzen</Link></li>
                        <li><Link to={{ pathname: "/", hash: "#faq" }}>FAQ</Link></li>
                    </ul>
                </nav>

                <nav className="footer__col" aria-label="Account">
                    <h2>Account</h2>
                    <ul>
                        <li><a href={dashboardLinks.signIn}>Aanmelden</a></li>
                        <li><a href={dashboardLinks.register}>Gratis starten</a></li>
                    </ul>
                </nav>

                <nav className="footer__col" aria-label="Juridisch">
                    <h2>Juridisch</h2>
                    <ul>
                        <li><Link to="/privacy">Privacybeleid</Link></li>
                        <li><Link to="/cookies">Cookiebeleid</Link></li>
                        <li><Link to="/voorwaarden">Algemene voorwaarden</Link></li>
                        <li><Link to="/colofon">Colofon</Link></li>
                        <li><button type="button" className="footer__link-button" onClick={openSettings}>Cookie-instellingen</button></li>
                    </ul>
                </nav>
            </div>

            <div className="container footer__bottom">
                <p>© {year} KampConnect. Alle rechten voorbehouden.</p>
            </div>
        </footer>
    );
};

export default Footer;
