import { useEffect } from "react";
import { Outlet, useLocation } from "react-router";
import Navbar from "./Navbar";
import Footer from "./Footer";
import CookieBanner from "./CookieBanner";

/** Scrollt naar #anker als de URL er een heeft, anders naar boven bij een nieuwe pagina. */
function useScrollToHash() {
    const { pathname, hash, key } = useLocation();

    useEffect(() => {
        if (hash) {
            document.getElementById(decodeURIComponent(hash.slice(1)))?.scrollIntoView();
        } else {
            window.scrollTo({ top: 0 });
        }
    }, [pathname, hash, key]);
}

/**
 * Laat elementen met data-reveal zacht inschuiven zodra ze in beeld komen.
 * Zonder JavaScript of met "beperkte beweging" blijft alles gewoon zichtbaar (zie LandingPage.css).
 */
function useReveal() {
    const { pathname } = useLocation();

    useEffect(() => {
        if (!("IntersectionObserver" in window)) return;
        document.documentElement.classList.add("js-reveal");

        const observer = new IntersectionObserver(entries => {
            for (const entry of entries) {
                if (entry.isIntersecting) {
                    entry.target.classList.add("is-visible");
                    observer.unobserve(entry.target);
                }
            }
        }, { rootMargin: "0px 0px -10% 0px" });

        document.querySelectorAll("[data-reveal]:not(.is-visible)").forEach(el => observer.observe(el));
        return () => observer.disconnect();
    }, [pathname]);
}

const SiteLayout = () => {
    useScrollToHash();
    useReveal();

    return (
        <>
            <a className="skip-link" href="#inhoud">Naar de inhoud</a>
            <Navbar />
            <main id="inhoud" tabIndex={-1}>
                <Outlet />
            </main>
            <Footer />
            <CookieBanner />
        </>
    );
};

export default SiteLayout;
