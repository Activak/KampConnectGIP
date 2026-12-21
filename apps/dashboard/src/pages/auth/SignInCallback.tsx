import { useEffect } from "react";
import { useAuth } from "react-oidc-context";
import { Navigate } from "react-router";

/** Pagina van vóór het inloggen (bv. /join/K7RM4QXP), enkel binnen deze app. */
function returnPath(state: unknown): string {
    const returnTo = (state as { returnTo?: unknown } | null | undefined)?.returnTo;
    return typeof returnTo === "string" && returnTo.startsWith("/") && !returnTo.startsWith("//") ? returnTo : "/";
}

const SignInCallback = () => {
    const auth = useAuth();

    useEffect(() => {
        if (auth.isAuthenticated) {
            window.history.replaceState(null, "", window.location.pathname);
        }
    }, [auth.isAuthenticated]);

    if (auth.isLoading) return <div>Laden...</div>;
    if (auth.error) return <div>Fout bij inloggen: {auth.error.message}</div>;
    if (auth.isAuthenticated) return <Navigate to={returnPath(auth.user?.state)} replace />;

    return <div>Bezig met inloggen...</div>;
};

export default SignInCallback;