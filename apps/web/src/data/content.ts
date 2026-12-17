/** Teksten van de landingspagina. Hier aanpassen i.p.v. in de JSX. */
import type { LucideIcon } from "lucide-react";
import { Layers, Link2, MonitorSmartphone, ShieldCheck, Target, UserCog } from "lucide-react";

export type Feature = { title: string; text: string; icon: LucideIcon };
export type Role = { title: string; text: string };
export type Plan = {
    id: string;
    name: string;
    price: string;
    priceNote: string;
    description: string;
    features: string[];
    cta: string;
    highlighted?: boolean;
};
export type Faq = { question: string; answer: string };

/** Uit Figma: sectie "Waarom KampConnect?" */
export const features: Feature[] = [
    { icon: Link2, title: "Koppeling aan kampen", text: "Alle gesprekken en aankondigingen worden gelinkt aan concrete kampen en groepen." },
    { icon: Layers, title: "Multi-kanaal", text: "Eén platform voor chat, e-mail, sms*, push en aankondigingen (*optioneel)." },
    { icon: UserCog, title: "Moderatie & rechten", text: "Beheer wie kan posten, lezen en reageren per rol en per kamp." },
    { icon: Target, title: "Gerichte doelgroepen", text: "Richt berichten naar ouders, animatoren, eindverantwoordelijken of kinderen – of allemaal." },
    { icon: ShieldCheck, title: "Veilig & AVG-proof", text: "Duidelijke bewaartermijnen, export en toestemmingen per kanaal." },
    { icon: MonitorSmartphone, title: "Mobiel & Web", text: "Naadloze ervaring op iOS, Android én in de browser." },
];

/** Uit Figma: sectie "Gemaakt voor iedereen" */
export const roles: Role[] = [
    { title: "Kantoor", text: "Centrale regie: templates, moderatie en analytics." },
    { title: "Eindverantwoordelijken", text: "Aankondigingen en chats per activiteit of dagplanning." },
    { title: "Animatoren", text: "Teamchat, last-minute updates en taakverdeling." },
    { title: "Ouders", text: "Snel op de hoogte via push of e-mail, met kamp-specifieke info en gemakkelijk contact met kantoor." },
    { title: "Kinderen", text: "Veilige, gemodereerde updates en foto’s." },
];

/**
 * Nog niet in Figma: sectie "Prijzen".
 * TODO: prijzen en limieten invullen zodra ze vastliggen.
 */
export const plans: Plan[] = [
    {
        id: "starter",
        name: "Starter",
        price: "Gratis",
        priceNote: "voor altijd",
        description: "Voor een kleine organisatie die wil proeven.",
        features: ["1 organisatie", "Tot 3 kampen per jaar", "Chat en aankondigingen", "Web en mobiele app"],
        cta: "Gratis starten",
    },
    {
        id: "organisatie",
        name: "Organisatie",
        price: "Op aanvraag",
        priceNote: "per seizoen",
        description: "Voor organisaties met meerdere kampen en teams.",
        features: ["Onbeperkt kampen", "E-mail en pushberichten", "Rollen en moderatie per kamp", "Export en bewaartermijnen"],
        cta: "Gratis starten",
        highlighted: true,
    },
    {
        id: "koepel",
        name: "Koepel",
        price: "Op maat",
        priceNote: "in overleg",
        description: "Voor koepels en federaties met meerdere afdelingen.",
        features: ["Meerdere organisaties", "Centrale templates", "Sms-kanaal (optioneel)", "Persoonlijke opstart"],
        cta: "Contact opnemen",
    },
];

/** Nog niet in Figma: sectie "FAQ". */
export const faqs: Faq[] = [
    {
        question: "Wat kost KampConnect?",
        answer: "Je kunt gratis starten met het Starter-pakket. Voor grotere organisaties werken we met een prijs per seizoen; bekijk de sectie Prijzen of neem contact op.",
    },
    {
        question: "Moeten ouders een app installeren?",
        answer: "Nee. Ouders kunnen de mobiele app gebruiken voor pushberichten, maar ze kunnen ook alles volgen via e-mail of in de browser.",
    },
    {
        question: "Wie kan berichten zien en versturen?",
        answer: "Dat bepaal je zelf per rol en per kamp. Kantoor en eindverantwoordelijken beheren de rechten; kinderen zien enkel gemodereerde updates.",
    },
    {
        question: "Is KampConnect AVG-proof?",
        answer: "Ja. We verwerken enkel de gegevens die nodig zijn, binnen de Europese Unie, met duidelijke bewaartermijnen. Meer lees je in ons privacybeleid.",
    },
    {
        question: "Kan ik mijn gegevens exporteren of laten verwijderen?",
        answer: "Ja. Beheerders kunnen gegevens exporteren, en elke gebruiker kan vragen om zijn gegevens te laten inzien, verbeteren of wissen.",
    },
    {
        question: "Werkt KampConnect voor meerdere organisaties tegelijk?",
        answer: "Ja. Hoor je bij meerdere organisaties, dan kies je na het aanmelden met welke organisatie je wilt werken.",
    },
];

/** Nog niet in Figma: sectie "Zo werkt het" (3 stappen). */
export const steps = [
    { title: "Maak je organisatie aan", text: "Registreer gratis, geef je organisatie een naam en je bent vertrokken." },
    { title: "Zet je kampen en groepen op", text: "Voeg kampen toe, verdeel deelnemers in groepen en ken rollen toe." },
    { title: "Nodig iedereen uit", text: "Ouders, animatoren en kinderen krijgen een uitnodiging en zien enkel wat voor hen bedoeld is." },
];

export type Photo = { src: string; alt: string; credit: string };

/** Foto's van Pexels (gratis licentie), lokaal gehost in public/photos. */
export const photos = {
    kampGroep: { src: "/photos/kamp-groep", alt: "Een groep kinderen zit samen bij een tent op kamp", credit: "cottonbro studio" },
    parachute: { src: "/photos/parachute", alt: "Kinderen spelen met een kleurrijk parachutedoek op een grasveld", credit: "RDNE Stock project" },
    touwtrekken: { src: "/photos/touwtrekken", alt: "Kinderen doen aan touwtrekken op een zonnige dag", credit: "RDNE Stock project" },
    verkenners: { src: "/photos/verkenners", alt: "Kinderen op verkenning met een verrekijker en een vergrootglas", credit: "cottonbro studio" },
    ouderGsm: { src: "/photos/ouder-gsm", alt: "Een mama en haar zoontje kijken samen naar een smartphone", credit: "Helena Lopes" },
    kampvuur: { src: "/photos/kampvuur", alt: "Een groep zit 's avonds rond een kampvuur", credit: "Federico Tomasoni" },
} satisfies Record<string, Photo>;

/** Sectie "Een kampdag met KampConnect": foto's als tijdlijn. */
export const campDay = [
    { time: "09:30", title: "Ochtendspel", text: "Animatoren zien het dagprogramma en last-minute wijzigingen in hun teamchat.", photo: photos.parachute },
    { time: "14:00", title: "Op verkenning", text: "Foto's gaan na moderatie naar de ouders van precies deze groep.", photo: photos.verkenners },
    { time: "16:30", title: "Groepsspel", text: "Eén aankondiging bereikt iedereen: via push, e-mail of in de browser.", photo: photos.touwtrekken },
];
