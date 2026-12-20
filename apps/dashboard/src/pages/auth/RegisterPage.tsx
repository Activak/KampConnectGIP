// Doel: hier komen bezoekers terecht via "Gratis starten" op de publieke site (apps/web → <dashboard>/register).
//
// TODO (zelf uit te werken):
// - Welke stappen horen bij registreren? Account aanmaken bij Identity én een eerste organisatie (tenant)?
// - Wie maakt het account aan: een registratiescherm van de Identity-service (OpenIddict) of een API-call vanuit hier?
//   Denk aan de afspraak: nooit zelf JWT's maken, inloggen loopt altijd via /oauth2/authorize.
// - Wat als de bezoeker al aangemeld is? (doorsturen naar /dashboard of /choose-tenant)
// - Akkoord met algemene voorwaarden en privacybeleid vragen (links naar de publieke site).

const RegisterPage = () => {
    return (
        <h1>Registreren</h1>
    );
};

export default RegisterPage;
