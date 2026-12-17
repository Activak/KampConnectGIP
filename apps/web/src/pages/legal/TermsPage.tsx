import { Link } from "react-router";
import LegalPage, { Todo } from "./LegalPage";

const TermsPage = () => (
    <LegalPage title="Algemene voorwaarden" updated="17 december 2026">
        <p>
            Deze algemene voorwaarden gelden voor het gebruik van de website en het platform KampConnect,
            aangeboden door <Todo>juridische naam van de onderneming</Todo>, ondernemingsnummer{" "}
            <Todo>KBO-nummer</Todo> (hierna “KampConnect”). Door een account aan te maken of het platform te
            gebruiken, aanvaard je deze voorwaarden.
        </p>

        <h2>1. Definities</h2>
        <ul>
            <li><strong>Organisatie</strong>: de vereniging, onderneming of overheid die KampConnect gebruikt om haar kampen te beheren.</li>
            <li><strong>Gebruiker</strong>: elke persoon met een account, zoals medewerkers van kantoor, eindverantwoordelijken, animatoren, ouders en kinderen.</li>
            <li><strong>Inhoud</strong>: alle berichten, aankondigingen, foto’s en andere gegevens die gebruikers op het platform plaatsen.</li>
        </ul>

        <h2>2. De dienst</h2>
        <p>
            KampConnect biedt een platform voor communicatie rond kampen: chat, aankondigingen en berichten
            via e-mail, push en optioneel sms. De functies hangen af van het gekozen pakket (zie{" "}
            <Link to={{ pathname: "/", hash: "#prijzen" }}>Prijzen</Link>). We mogen het platform verbeteren en
            aanpassen, zolang de kernfuncties van je pakket behouden blijven.
        </p>

        <h2>3. Account en toegang</h2>
        <ul>
            <li>Je geeft bij registratie juiste en volledige gegevens op en houdt ze actueel.</li>
            <li>Je houdt je aanmeldgegevens geheim. Je bent verantwoordelijk voor wat er via je account gebeurt.</li>
            <li>De organisatie bepaalt wie toegang krijgt en met welke rol. Een organisatie die gebruikers uitnodigt, staat ervoor in dat ze dat mag.</li>
            <li>Kinderen jonger dan 13 jaar gebruiken het platform enkel met toestemming van een ouder of voogd.</li>
        </ul>

        <h2>4. Aanvaardbaar gebruik</h2>
        <p>Het is niet toegestaan om via KampConnect:</p>
        <ul>
            <li>onwettige, kwetsende, discriminerende of intimiderende inhoud te verspreiden;</li>
            <li>beelden van personen te delen zonder de vereiste toestemming;</li>
            <li>reclame of ongevraagde berichten te versturen die niets met de kampwerking te maken hebben;</li>
            <li>de beveiliging van het platform te omzeilen of het platform te overbelasten.</li>
        </ul>
        <p>
            Bij misbruik mogen we inhoud verwijderen en een account tijdelijk of definitief blokkeren. Waar
            mogelijk verwittigen we de organisatie eerst.
        </p>

        <h2>5. Inhoud en intellectuele eigendom</h2>
        <p>
            Je blijft eigenaar van de inhoud die je plaatst. Je geeft KampConnect enkel het recht om die inhoud
            te bewaren en te tonen voor zover dat nodig is om de dienst te leveren. De software, het ontwerp en
            het merk KampConnect blijven eigendom van KampConnect.
        </p>

        <h2>6. Persoonsgegevens</h2>
        <p>
            We verwerken persoonsgegevens volgens ons <Link to="/privacy">privacybeleid</Link>. Voor gegevens die
            een organisatie invoert, treden we op als verwerker. De organisatie blijft dan
            verwerkingsverantwoordelijke, en de afspraken staan in de verwerkersovereenkomst.
        </p>

        <h2>7. Prijzen en betaling</h2>
        <p>
            Het Starter-pakket is gratis. Betalende pakketten worden per seizoen gefactureerd volgens de offerte
            of de prijs die bij de bestelling vermeld staat. Facturen zijn betaalbaar binnen 30 dagen. Bij
            laattijdige betaling mogen we de toegang tot betalende functies opschorten na een schriftelijke
            herinnering.
        </p>

        <h2>8. Beschikbaarheid en aansprakelijkheid</h2>
        <p>
            We doen ons best om KampConnect altijd beschikbaar en veilig te houden, maar we kunnen niet
            garanderen dat het platform nooit onderbroken wordt. KampConnect vervangt geen noodcommunicatie:
            gebruik bij dringende situaties altijd ook de telefoon en de hulpdiensten.
        </p>
        <p>
            Onze aansprakelijkheid is beperkt tot directe schade en tot het bedrag dat de organisatie in de
            voorbije twaalf maanden betaalde, behalve bij opzet of grove fout. Ten aanzien van consumenten
            gelden deze beperkingen enkel voor zover de wet ze toelaat.
        </p>

        <h2>9. Duur en beëindiging</h2>
        <p>
            Je kunt je account op elk moment stopzetten. Een organisatie kan haar gegevens vooraf exporteren.
            Na beëindiging verwijderen we de gegevens volgens de bewaartermijnen in het privacybeleid.
        </p>

        <h2>10. Wijzigingen</h2>
        <p>
            We kunnen deze voorwaarden wijzigen. Wezenlijke wijzigingen melden we minstens 30 dagen vooraf.
            Gebruik je KampConnect daarna verder, dan aanvaard je de nieuwe voorwaarden.
        </p>

        <h2>11. Toepasselijk recht en geschillen</h2>
        <p>
            Op deze voorwaarden is het Belgisch recht van toepassing. We zoeken bij een geschil eerst samen naar
            een oplossing. Lukt dat niet, dan zijn de rechtbanken van <Todo>arrondissement</Todo> bevoegd,
            onverminderd de dwingende regels die consumenten beschermen.
        </p>

        <h2>12. Contact</h2>
        <p>
            Vragen over deze voorwaarden? Mail naar <Todo>info@kampconnect.be</Todo> of bekijk de gegevens in
            het <Link to="/colofon">colofon</Link>.
        </p>
    </LegalPage>
);

export default TermsPage;
