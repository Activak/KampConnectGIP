import { BrowserRouter, Route, Routes } from "react-router";
import ChooseTenantPage from "./pages/tenants/ChooseTenantPage";
import { authConfig } from "./auth/AuthConfig";
import AppLayout from "./layouts/AppLayout";
import HomePage from "./pages/HomePage";
import DashboardPage from "./pages/dashboard/DashboardPage";
import NotFoundPage from "./pages/NotFoundPage";
import { AuthProvider } from "react-oidc-context";
import TenantsPage from "./pages/tenants/TenantsPage";
import SignInCallback from "./pages/auth/SignInCallback";
import SignOutCallBack from "./pages/auth/SignOutCallBack";
import RegisterPage from "./pages/auth/RegisterPage";
import CampsPage from "./pages/camps/CampsPage";
import NewCampPage from "./pages/camps/NewCampPage";
import CampDetailPage from "./pages/camps/CampDetailPage";
import JoinPage from "./pages/join/JoinPage";

const App = () => {
    return (
        <AuthProvider {...authConfig}>
            <BrowserRouter>
                <Routes>
                    <Route element={<AppLayout />}>
                        <Route path="/dashboard" element={<DashboardPage />} />
                        <Route path="/tenants" element={<TenantsPage />} />
                        <Route path="/camps">
                            <Route index element={<CampsPage />} />
                            <Route path="new" element={<NewCampPage />} />
                            <Route path=":campId" element={<CampDetailPage />} />
                        </Route>
                    </Route>
                    <Route path="/choose-tenant" element={<ChooseTenantPage />} />
                    <Route path="/" element={<HomePage />} />
                    <Route path="/register" element={<RegisterPage />} />
                    {/* Ouders via de QR-code van een kamp (inloggen zonder organisatie) */}
                    <Route path="/join/:code" element={<JoinPage />} />
                    <Route path="/signin-oidc" element={<SignInCallback />} />
                    <Route path="/signout-callback-oidc" element={<SignOutCallBack />} />
                    <Route path="*" element={<NotFoundPage />} />
                 </Routes>
           </BrowserRouter>
        </AuthProvider>
    );
};

export default App;