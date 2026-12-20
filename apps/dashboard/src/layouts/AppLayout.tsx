import { useCallback, useEffect, useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router';
import { useAuth } from 'react-oidc-context';
import { LogOut } from 'lucide-react';
import TenantSwitcher from '../components/tenantSwitcher';
import type { LayoutContext, PageHeader } from './pageHeader';
import './AppLayout.css';
import dashboardIcon from '../assets/icons/dashboard.svg';
import tentIcon from '../assets/icons/tent.svg';
import chatIcon from '../assets/icons/chat.svg';
import tasksIcon from '../assets/icons/tasks.svg';
import docIcon from '../assets/icons/doc.svg';
import settingsIcon from '../assets/icons/settings.svg';
import searchIcon from '../assets/icons/search.svg';
import bellIcon from '../assets/icons/bell.svg';
import notificationDot from '../assets/icons/notification-dot.svg';
import roleDot from '../assets/icons/role-dot.svg';

const navItems = [
    { to: '/dashboard', label: 'Dashboard', icon: dashboardIcon },
    { to: '/camps', label: 'Kampen', icon: tentIcon },
    { to: '/chat', label: 'Chat', icon: chatIcon },
    { to: '/taken', label: 'Taken', icon: tasksIcon },
    { to: '/documenten', label: 'Documenten', icon: docIcon },
    { to: '/instellingen', label: 'Instellingen', icon: settingsIcon }
];

/** Titel van de topbar als een pagina zelf niets zet. */
const defaultHeaders: Record<string, PageHeader> = {
    '/dashboard': { title: 'Dashboard' },
    '/camps': { title: 'Kampen' },
    '/camps/new': { title: 'Nieuw kamp' },
    '/tenants': { title: 'Organisaties' }
};

/** Rolnaam voluit bij de badge (rolcodes uit KampConnect.Shared.Contracts RoleCodes). */
const roleLabels: Record<string, string> = {
    tenant_admin: 'Organisatiebeheerder',
    staff: 'Leiding',
    guardian: 'Ouder'
};

function getRoles(value: unknown): string[] {
    if (Array.isArray(value)) return value.map(String);
    if (typeof value === 'string') return [value];
    return [];
}

function initials(text: string) {
    return text
        .split(/[\s.@_-]+/)
        .filter(Boolean)
        .slice(0, 2)
        .map(word => word.charAt(0).toUpperCase())
        .join('');
}

const AppLayout = () => {
    const auth = useAuth();
    const navigate = useNavigate();
    const { pathname } = useLocation();
    const [header, setHeaderState] = useState<(PageHeader & { path: string }) | null>(null);
    const setHeader = useCallback((value: PageHeader & { path: string }) => setHeaderState(value), []);

    // Niet ingelogd: terug naar de start (die stuurt door naar de login).
    useEffect(() => {
        if (auth.isLoading || auth.activeNavigator || auth.error) return;
        if (!auth.isAuthenticated) navigate('/', { replace: true });
    }, [auth.isLoading, auth.activeNavigator, auth.error, auth.isAuthenticated, navigate]);

    // Enkel de header van de huidige pagina tonen, anders de standaardtitel.
    const current = header?.path === pathname ? header : defaultHeaders[pathname] ?? { title: 'KampConnect' };

    const profile = auth.user?.profile;
    const email = profile?.email ?? '';
    const displayName = profile?.name ?? (email ? email.split('@')[0] : 'Gebruiker');
    const roles = getRoles(profile?.roles);
    const roleLabel = roles.map(r => roleLabels[r]).find(Boolean);

    const context: LayoutContext = { setHeader };

    return(
        <div className="app">
            <aside className="sidebar">
                <img className="sidebar-logo" src="/LogoWide.png" alt="KampConnect" />
                <TenantSwitcher />
                <nav>
                    <ul>
                        {navItems.map(item => (
                            <li key={item.to}>
                                <NavLink to={item.to}>
                                    <img src={item.icon} width={20} height={20} alt="" aria-hidden="true" />
                                    {item.label}
                                </NavLink>
                            </li>
                        ))}
                    </ul>
                </nav>
                <div className="sidebar-spacer" />
                <div className="sidebar-user">
                    <div className="sidebar-user-row">
                        <span className="sidebar-user-avatar" aria-hidden="true">{initials(displayName)}</span>
                        <span className="sidebar-user-name">
                            <span className="sidebar-user-fullname">{displayName}</span>
                            {email && <span className="sidebar-user-email">{email}</span>}
                        </span>
                        <button className="signout-button" title="Uitloggen" aria-label="Uitloggen" onClick={() => auth.signoutRedirect()}>
                            <LogOut size={16} aria-hidden="true" />
                        </button>
                    </div>
                    {roleLabel && (
                        <span className="role-badge">
                            <img src={roleDot} width={8} height={8} alt="" aria-hidden="true" />
                            {roleLabel}
                        </span>
                    )}
                </div>
            </aside>
            <div className="main-area">
                <header className="topbar">
                    <div className="topbar-title">
                        <h1>{current.title}</h1>
                        {current.subtitle && <p>{current.subtitle}</p>}
                    </div>
                    {/* Zoeken en meldingen: enkel vormgeving, nog zonder functie */}
                    <label className="topbar-search">
                        <img src={searchIcon} width={20} height={20} alt="" aria-hidden="true" />
                        <input type="search" placeholder="Zoek kampen, contacten, berichten…" aria-label="Zoeken" />
                    </label>
                    <div className="topbar-right">
                        <span className="topbar-lang">NL</span>
                        <button className="topbar-bell" type="button" aria-label="Meldingen">
                            <img src={bellIcon} width={20} height={20} alt="" aria-hidden="true" />
                            <img className="topbar-bell-dot" src={notificationDot} width={8} height={8} alt="" aria-hidden="true" />
                        </button>
                    </div>
                </header>
                <main className="content">
                    <Outlet context={context} />
                </main>
            </div>
        </div>
    )
};

export default AppLayout;
