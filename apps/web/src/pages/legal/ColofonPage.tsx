import { Link } from "react-router";
import { photos } from "../../data/content";
import LegalPage, { Todo } from "./LegalPage";

/** Wettelijk verplichte identificatiegegevens (Wetboek van economisch recht, art. III.74 en XII.6). */
const ColofonPage = () => (
    <LegalPage title="Colofon" updated="17 december 2026">
        <p>
            Op deze pagina vind je wie achter KampConnect staat en hoe je ons kunt bereiken.
        </p>

        <h2>Uitgever</h2>
        <dl>
            <dt>Naam</dt>
            <dd><Todo>juridische naam en rechtsvorm</Todo></dd>
            <dt>Maatschappelijke zetel</dt>
            <dd><Todo>straat, nummer, postcode, gemeente</Todo>, België</dd>
            <dt>Ondernemingsnummer</dt>
            <dd><Todo>KBO-nummer</Todo></dd>
            <dt>Btw-nummer</dt>
            <dd><Todo>BE 0xxx.xxx.xxx</Todo></dd>
            <dt>Rechtspersonenregister</dt>
            <dd><Todo>RPR + rechtbank</Todo></dd>
        </dl>

        <h2>Contact</h2>
        <dl>
            <dt>E-mail</dt>
            <dd><Todo>info@kampconnect.be</Todo></dd>
            <dt>Telefoon</dt>
            <dd><Todo>telefoonnummer</Todo></dd>
            <dt>Privacyvragen</dt>
            <dd><Todo>privacy@kampconnect.be</Todo></dd>
        </dl>

        <h2>Hosting</h2>
        <p>
            Deze website en het platform worden gehost door <Todo>naam en adres hostingpartner</Todo>, binnen de
            Europese Economische Ruimte.
        </p>

        <h2>Intellectuele eigendom</h2>
        <p>
            Teksten, ontwerp, logo en software van KampConnect zijn beschermd door het auteursrecht en het
            merkenrecht. Overname is enkel toegestaan met voorafgaande schriftelijke toestemming.
        </p>

        <h2>Foto’s</h2>
        <p>
            De foto’s op deze website komen van <a href="https://www.pexels.com" target="_blank" rel="noreferrer">Pexels</a> en
            worden gebruikt onder de <a href="https://www.pexels.com/license/" target="_blank" rel="noreferrer">Pexels-licentie</a>.
            Ze worden van onze eigen server geladen. Met dank aan de fotografen:
        </p>
        <ul>
            {Object.values(photos).map(p => (
                <li key={p.src}>{p.alt}: {p.credit}</li>
            ))}
        </ul>

        <h2>Meer informatie</h2>
        <ul>
            <li><Link to="/privacy">Privacybeleid</Link></li>
            <li><Link to="/cookies">Cookiebeleid</Link></li>
            <li><Link to="/voorwaarden">Algemene voorwaarden</Link></li>
        </ul>
    </LegalPage>
);

export default ColofonPage;
