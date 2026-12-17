import type { AuthProviderProps } from "react-oidc-context";
import { getTenantSlugFromHost } from "./tenantHost";

// Organisatie uit het subdomein (activak.staging.kampconnect.be → "activak"); null op app./localhost.
const tenantSlug = getTenantSlugFromHost();

// Redirect-URI's volgen het adres waarop de app geopend is: tokens worden per subdomein bewaard,
// dus de login moet ook op hetzelfde subdomein terugkomen. Identity moet die URI's wel kennen.
const origin = window.location.origin;

export const authConfig: AuthProviderProps = {
    authority: import.meta.env.VITE_OIDC_AUTHORITY,
    client_id: import.meta.env.VITE_OIDC_CLIENT_ID,
    redirect_uri: `${origin}/signin-oidc`,
    post_logout_redirect_uri: `${origin}/signout-callback-oidc`,
    response_type: "code",
    scope: "openid email roles",
    // Op een organisatie-subdomein vragen we Identity om meteen in die organisatie in te loggen.
    extraQueryParams: tenantSlug ? { tenant: tenantSlug } : undefined,
    onSigninCallback: () => {
        window.history.replaceState(null, "", window.location.pathname);
    }
};
