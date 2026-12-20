import { useEffect } from "react";
import { useLocation, useOutletContext } from "react-router";

/** Titel en ondertitel in de topbar ("Kampen" / "Chiro Sint-Jan · 4 kampen"). */
export interface PageHeader {
    title: string;
    subtitle?: string;
}

/** Wat AppLayout via de Outlet doorgeeft aan de pagina's. */
export interface LayoutContext {
    setHeader: (header: PageHeader & { path: string }) => void;
}

/** Zet de titel van de topbar voor de huidige pagina. */
export function usePageHeader(title: string, subtitle?: string) {
    const { setHeader } = useOutletContext<LayoutContext>();
    const { pathname } = useLocation();

    useEffect(() => {
        setHeader({ path: pathname, title, subtitle });
    }, [setHeader, pathname, title, subtitle]);
}
