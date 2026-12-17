import { Link } from "react-router";
import LegalPage, { Todo } from "./LegalPage";

const PrivacyPage = () => (
    <LegalPage title="Privacybeleid" updated="17 december 2026">
        <p>
            KampConnect helpt organisaties om te communiceren met ouders, animatoren, eindverantwoordelijken
            en kinderen. Daarbij verwerken we persoonsgegevens, soms ook van minderjarigen. In dit
            privacybeleid lees je welke gegevens dat zijn, waarom we ze verwerken en welke rechten je hebt,
            in overeenstemming met de Algemene Verordening Gegevensbescherming (AVG/GDPR) en de Belgische
            wet van 30 juli 2018.
        </p>

        <h2>1. Wie is verantwoordelijk?</h2>
        <p>
            Voor de website en voor de accounts op het platform is <Todo>juridische naam van de onderneming</Todo>,
            met maatschappelijke zetel te <Todo>adres</Todo> en ondernemingsnummer <Todo>KBO-nummer</Todo>,
            de verwerkingsverantwoordelijke (hierna “KampConnect”, “wij”).
        </p>
        <p>
            Gegevens die een organisatie in KampConnect invoert over haar kampen, deelnemers en ouders,
            verwerken wij <strong>in opdracht van die organisatie</strong>. Voor die gegevens is de organisatie
            de verwerkingsverantwoordelijke en zijn wij verwerker. De afspraken daarover staan in een
            verwerkersovereenkomst. Met vragen over die gegevens kun je in de eerste plaats terecht bij de
            organisatie zelf.
        </p>
        <p>
            Contact over privacy: <Todo>privacy@kampconnect.be</Todo>.
        </p>

        <h2>2. Welke gegevens verwerken we?</h2>
        <table>
            <thead>
                <tr><th scope="col">Categorie</th><th scope="col">Voorbeelden</th><th scope="col">Doel</th><th scope="col">Rechtsgrond</th></tr>
            </thead>
            <tbody>
                <tr>
                    <td>Accountgegevens</td>
                    <td>Naam, e-mailadres, wachtwoord (versleuteld opgeslagen), rol, organisatie</td>
                    <td>Je laten aanmelden en toegang geven tot je organisatie</td>
                    <td>Uitvoering van de overeenkomst</td>
                </tr>
                <tr>
                    <td>Communicatie</td>
                    <td>Chatberichten, aankondigingen, foto’s, leesbevestigingen</td>
                    <td>De communicatie binnen een kamp mogelijk maken</td>
                    <td>Uitvoering van de overeenkomst (in opdracht van de organisatie)</td>
                </tr>
                <tr>
                    <td>Deelnemersgegevens</td>
                    <td>Naam en groep van een kind, gekoppelde ouders</td>
                    <td>Berichten naar de juiste personen sturen</td>
                    <td>Zoals bepaald door de organisatie (verwerkersovereenkomst)</td>
                </tr>
                <tr>
                    <td>Kanaalvoorkeuren</td>
                    <td>Toestemming voor push, e-mail of sms</td>
                    <td>Je enkel bereiken via de kanalen die je kiest</td>
                    <td>Toestemming</td>
                </tr>
                <tr>
                    <td>Technische gegevens</td>
                    <td>IP-adres, browsertype, foutmeldingen, beveiligingslogs</td>
                    <td>Beveiliging en goede werking van het platform</td>
                    <td>Gerechtvaardigd belang</td>
                </tr>
                <tr>
                    <td>Statistieken</td>
                    <td>Geanonimiseerde bezoekersgegevens van de website</td>
                    <td>De website verbeteren</td>
                    <td>Toestemming (zie <Link to="/cookies">cookiebeleid</Link>)</td>
                </tr>
            </tbody>
        </table>
        <p>
            We vragen nooit meer gegevens dan nodig. We verkopen geen persoonsgegevens en gebruiken ze niet
            voor reclame.
        </p>

        <h2>3. Kinderen</h2>
        <p>
            KampConnect wordt ook gebruikt in contact met kinderen. Kinderen jonger dan 13 jaar kunnen enkel
            een account krijgen met toestemming van een ouder of voogd, overeenkomstig artikel 7 van de
            Belgische wet van 30 juli 2018. Kinderen zien enkel gemodereerde berichten van hun eigen kamp.
            Foto’s van kinderen worden alleen gedeeld als de organisatie daarvoor de nodige toestemming heeft.
        </p>

        <h2>4. Met wie delen we gegevens?</h2>
        <p>We delen gegevens enkel met:</p>
        <ul>
            <li>de organisatie(s) waarvan je lid bent, binnen de rechten van je rol;</li>
            <li>
                dienstverleners die ons helpen het platform te laten draaien, zoals onze hostingpartner
                (<Todo>naam hostingpartner</Todo>) en, als je die kanalen gebruikt, een verzender van
                e-mail, push- of sms-berichten (<Todo>namen dienstverleners</Todo>). Zij werken enkel volgens
                onze instructies;
            </li>
            <li>overheden, als de wet ons daartoe verplicht.</li>
        </ul>
        <p>
            Onze servers staan in de Europese Economische Ruimte. Worden gegevens toch buiten de EER
            doorgegeven, dan gebeurt dat enkel met passende waarborgen, zoals de
            modelcontractbepalingen van de Europese Commissie.
        </p>

        <h2>5. Hoelang bewaren we gegevens?</h2>
        <ul>
            <li>Accountgegevens: zolang je account actief is, en tot 30 dagen na verwijdering (back-ups).</li>
            <li>Communicatie en deelnemersgegevens: volgens de bewaartermijn die de organisatie instelt, standaard <Todo>termijn</Todo> na het einde van het kamp.</li>
            <li>Beveiligingslogs: maximaal 12 maanden.</li>
            <li>Facturatiegegevens: 7 jaar, zoals de boekhoudwetgeving vereist.</li>
        </ul>

        <h2>6. Beveiliging</h2>
        <p>
            We beveiligen gegevens met onder meer versleutelde verbindingen (HTTPS), versleutelde opslag van
            wachtwoorden, toegangsrechten per rol en per kamp, en strikte scheiding tussen organisaties.
        </p>

        <h2>7. Jouw rechten</h2>
        <p>Je hebt het recht om:</p>
        <ul>
            <li>je gegevens in te zien en er een kopie van te krijgen;</li>
            <li>onjuiste gegevens te laten verbeteren;</li>
            <li>je gegevens te laten wissen;</li>
            <li>de verwerking te laten beperken of er bezwaar tegen te maken;</li>
            <li>je gegevens over te dragen in een gangbaar formaat;</li>
            <li>een gegeven toestemming op elk moment in te trekken.</li>
        </ul>
        <p>
            Stuur je verzoek naar <Todo>privacy@kampconnect.be</Todo>. We antwoorden binnen een maand. Gaat het
            over gegevens die een organisatie beheert, dan sturen we je verzoek door naar die organisatie.
        </p>
        <p>
            Ben je het niet eens met hoe we met je gegevens omgaan? Dan kun je een klacht indienen bij de
            Gegevensbeschermingsautoriteit, Drukpersstraat 35, 1000 Brussel,{" "}
            <a href="https://www.gegevensbeschermingsautoriteit.be" target="_blank" rel="noreferrer">www.gegevensbeschermingsautoriteit.be</a>.
        </p>

        <h2>8. Wijzigingen</h2>
        <p>
            We kunnen dit privacybeleid aanpassen. Bij belangrijke wijzigingen verwittigen we gebruikers via
            het platform of per e-mail. De datum bovenaan toont wanneer het beleid laatst werd gewijzigd.
        </p>
    </LegalPage>
);

export default PrivacyPage;
