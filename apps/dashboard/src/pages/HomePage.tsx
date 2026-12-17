import { useEffect, useRef } from "react";
import { useAuth } from "react-oidc-context";
import { useNavigate } from "react-router";
import { getTenantSlugFromHost } from "../auth/tenantHost";

// Verandert niet tijdens het leven van de pagina (komt uit het adres).
const tenantSlug = getTenantSlugFromHost();

const HomePage = () => {
    const { isLoading, activeNavigator, error, isAuthenticated, user, signinRedirect } = useAuth();
    const navigate = useNavigate();
    const tenantId = user?.profile?.tenant_id;
    const hasRedirected = useRef(false);

    useEffect(() => {
        if (isLoading || activeNavigator || error) return;

        if (isAuthenticated) {
            // Op activak.… hoort het token bij die organisatie; lukte dat niet, dan geen keuzepagina
            // (die hoort op app.…) maar de melding hieronder.
            if (tenantId != null) navigate("/dashboard", { replace: true });
            else if (!tenantSlug) navigate("/choose-tenant", { replace: true });
        } else if (!hasRedirected.current) {
            hasRedirected.current = true;
            void signinRedirect();
        }
    }, [isLoading, activeNavigator, error, isAuthenticated, tenantId, signinRedirect, navigate]);

    return (
        <>
            {(isLoading || activeNavigator) && <p>Loading...</p>}
            {error && <p>Error: {error.message}</p>}
            {isAuthenticated && tenantId == null && tenantSlug && (
                <p>Je bent ingelogd, maar (nog) niet in de organisatie <strong>{tenantSlug}</strong>.
                    Ben je wel lid van deze organisatie?</p>
            )}
        </>
    );
}

export default HomePage;
