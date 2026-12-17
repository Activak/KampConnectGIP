import { BrowserRouter, Route, Routes } from "react-router";
import CookieConsentProvider from "./components/CookieConsentProvider";
import SiteLayout from "./components/SiteLayout";
import LandingPage from "./pages/LandingPage";
import NotFoundPage from "./pages/NotFoundPage";
import PrivacyPage from "./pages/legal/PrivacyPage";
import CookiePage from "./pages/legal/CookiePage";
import TermsPage from "./pages/legal/TermsPage";
import ColofonPage from "./pages/legal/ColofonPage";

const App = () => (
    <CookieConsentProvider>
        <BrowserRouter>
            <Routes>
                <Route element={<SiteLayout />}>
                    <Route path="/" element={<LandingPage />} />
                    <Route path="/privacy" element={<PrivacyPage />} />
                    <Route path="/cookies" element={<CookiePage />} />
                    <Route path="/voorwaarden" element={<TermsPage />} />
                    <Route path="/colofon" element={<ColofonPage />} />
                    <Route path="*" element={<NotFoundPage />} />
                </Route>
            </Routes>
        </BrowserRouter>
    </CookieConsentProvider>
);

export default App;
