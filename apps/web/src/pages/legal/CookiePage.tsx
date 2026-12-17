import { Link } from "react-router";
import { useCookieConsent } from "../../hooks/cookieConsent";
import LegalPage from "./LegalPage";

const CookiePage = () => {
    const { consent, openSettings } = useCookieConsent();

    return (
        <LegalPage title="Cookiebeleid" updated="17 december 2026">
            <p>
                Cookies zijn kleine bestanden die een website op je toestel bewaart. Gelijkaardige technieken,
                zoals <em>local storage</em>, vallen onder dezelfde regels. Volgens de Belgische wet van
                13 juni 2005 betreffende de elektronische communicatie mogen we enkel zonder toestemming
                opslaan wat strikt noodzakelijk is. Voor al het andere vragen we eerst je toestemming.
            </p>

            <h2>1. Welke cookies gebruiken we?</h2>

            <h3>Noodzakelijk (altijd aan)</h3>
            <table>
                <thead>
                    <tr><th scope="col">Naam</th><th scope="col">Type</th><th scope="col">Doel</th><th scope="col">Bewaartermijn</th></tr>
                </thead>
                <tbody>
                    <tr>
                        <td><code>kc-cookie-consent</code></td>
                        <td>Local storage</td>
                        <td>Onthoudt je cookiekeuze, zodat we niet bij elk bezoek opnieuw vragen.</td>
                        <td>Tot je de keuze wijzigt of je browsergegevens wist</td>
                    </tr>
                </tbody>
            </table>
            <p>
                Meld je je aan via de knop <em>Aanmelden</em>, dan kom je op het dashboard van KampConnect.
                Daar zijn sessiegegevens nodig om je aangemeld te houden. Ook die zijn strikt noodzakelijk.
            </p>

            <h3>Statistieken (enkel met toestemming)</h3>
            <p>
                Met je toestemming meten we op een geanonimiseerde manier hoe de website gebruikt wordt, bv.
                welke pagina’s het vaakst bezocht worden. Momenteel is er nog geen statistiekentool actief.
                Voegen we er een toe, dan vermelden we die hier met naam, doel en bewaartermijn.
            </p>

            <h3>Geen advertentie- of trackingcookies</h3>
            <p>
                We gebruiken geen cookies voor reclame en laden geen trackers van sociale netwerken. Lettertypes
                worden van onze eigen server geladen, niet van een externe dienst.
            </p>

            <h2>2. Je keuze aanpassen</h2>
            <p>
                Je huidige keuze:{" "}
                <strong>
                    {consent === null
                        ? "nog geen keuze gemaakt"
                        : consent.analytics ? "noodzakelijk en statistieken" : "alleen noodzakelijk"}
                </strong>.
            </p>
            <p>
                <button type="button" className="btn btn--light btn--small" onClick={openSettings}>
                    Cookie-instellingen wijzigen
                </button>
            </p>
            <p>
                Je kunt cookies ook altijd verwijderen of blokkeren via de instellingen van je browser. Sommige
                onderdelen werken dan mogelijk niet meer zoals bedoeld.
            </p>

            <h2>3. Meer informatie</h2>
            <p>
                Hoe we met persoonsgegevens omgaan, lees je in ons <Link to="/privacy">privacybeleid</Link>.
            </p>
        </LegalPage>
    );
};

export default CookiePage;
