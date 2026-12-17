/** Basis-URL van het dashboard, zonder slash op het einde. */
const dashboardUrl = (import.meta.env.VITE_DASHBOARD_URL ?? "http://localhost:5173").replace(/\/+$/, "");

/** Links naar het dashboard: de publieke site bevat zelf geen login- of registratielogica. */
export const dashboardLinks = {
    /** De root van het dashboard start de login via Identity (OpenIddict). */
    signIn: `${dashboardUrl}/`,
    /** Registratie: de pagina en alle logica staan in het dashboard. */
    register: `${dashboardUrl}/register`,
};
