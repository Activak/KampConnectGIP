import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { useParams } from "react-router";
import { useAuth } from "react-oidc-context";
import { getInvitePreview, requestJoin } from "../../api/campApi";
import { addChild, createFamily, createMe, FamilyMemberState, FamilyRole, getFamilies, getFamilyMembers, getMe } from "../../api/userApi";
import { ApiError } from "../../api/apiError";
import type { Family, FamilyMember, InvitePreview, JoinRequest, UserProfile } from "../../api/types";
import { formatAges, formatPeriod } from "../../utils/campFormat";
import "./JoinPage.css";

/** Alles wat de pagina nodig heeft na het inloggen. */
interface JoinData {
    preview: InvitePreview;
    /** null = nog geen profiel in de User-service */
    me: UserProfile | null;
    /** Eerste gezin waarin de gebruiker ouder is (null = nog geen gezin) */
    family: Family | null;
    children: FamilyMember[];
}

async function loadJoinData(accessToken: string, code: string): Promise<JoinData> {
    const [preview, me] = await Promise.all([getInvitePreview(accessToken, code), getMe(accessToken)]);
    if (!me) return { preview, me: null, family: null, children: [] };

    const families = await getFamilies(accessToken);
    const family = families.find(f => f.myRole === FamilyRole.Guardian) ?? null;
    const members = family ? await getFamilyMembers(accessToken, family.familyId) : [];
    const children = members.filter(m => m.roleType === FamilyRole.Child && m.status === FamilyMemberState.Active);

    return { preview, me, family, children };
}

/** Foutmelding in mensentaal; de Camp-service zet de foutcode in de title. */
function errorText(error: unknown): string {
    if (error instanceof ApiError) {
        if (error.status === 429) return "Te veel pogingen. Probeer het over een minuut opnieuw.";
        if (error.title === "AlreadyRequested") return "Voor dit kind staat al een aanvraag open.";
        if (error.title === "AlreadyParticipant") return "Dit kind is al ingeschreven voor dit kamp.";
        if (error.status === 404) return "Deze code werkt niet (meer). Vraag de leiding om een nieuwe.";
        return Object.values(error.errors).flat().join(", ") || error.title || error.message;
    }
    return error instanceof Error ? error.message : String(error);
}

const Card = ({ title, sub, children }: { title: string; sub?: ReactNode; children?: ReactNode }) => (
    <div className="join-page">
        <main className="card">
            <img className="logo" src="/LogoWide.png" alt="KampConnect" />
            <h1>{title}</h1>
            {sub && <p className="sub">{sub}</p>}
            {children}
        </main>
    </div>
);

/**
 * /join/:code — hier komt een ouder terecht via de QR-code van een kamp.
 * Inloggen gebeurt zonder organisatie (de ouder is nog geen lid); na goedkeuring door de leiding
 * krijgt de ouder toegang tot de organisatie.
 */
const JoinPage = () => {
    const { code = "" } = useParams();
    const auth = useAuth();
    const accessToken = auth.user?.access_token;

    const [data, setData] = useState<JoinData | null>(null);
    const [loadError, setLoadError] = useState<string | null>(null);
    const [reloadKey, setReloadKey] = useState(0);

    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string | null>(null);
    const [selectedChildId, setSelectedChildId] = useState<string | null>(null);
    const [showChildForm, setShowChildForm] = useState(false);
    // Geboortedatum kennen we enkel van kinderen die hier net toegevoegd zijn (niet in de ledenlijst)
    const [birthDates, setBirthDates] = useState<Record<string, string>>({});
    const [done, setDone] = useState<JoinRequest | null>(null);

    useEffect(() => {
        if (!accessToken || !code) return;
        let cancelled = false;

        loadJoinData(accessToken, code)
            .then(result => { if (!cancelled) { setData(result); setLoadError(null); } })
            .catch(e => { if (!cancelled) setLoadError(errorText(e)); });

        return () => { cancelled = true; };
    }, [accessToken, code, reloadKey]);

    // Eén kind: meteen geselecteerd. Geen kinderen: meteen het formulier.
    const children = data?.children ?? [];
    const effectiveChildId = selectedChildId ?? (children.length === 1 ? children[0].userId : null);
    const childFormOpen = showChildForm || (data?.me != null && children.length === 0);

    const run = async (action: () => Promise<void>) => {
        setBusy(true);
        setError(null);
        try {
            await action();
        } catch (e) {
            setError(errorText(e));
        } finally {
            setBusy(false);
        }
    };

    const submitProfile = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const form = new FormData(event.currentTarget);
        void run(async () => {
            await createMe(accessToken!, {
                firstName: String(form.get("firstName")).trim(),
                lastName: String(form.get("lastName")).trim(),
                birthDate: String(form.get("birthDate")),
                preferredLanguage: "nl"
            });
            setReloadKey(k => k + 1);
        });
    };

    const submitChild = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!data?.me) return;
        const me = data.me;
        const form = new FormData(event.currentTarget);
        const birthDate = String(form.get("birthDate"));
        void run(async () => {
            // Eerste kind: eerst een gezin aanmaken (de ouder wordt er zelf guardian van)
            const family = data.family ?? await createFamily(accessToken!, `Gezin ${me.lastName}`);
            const child = await addChild(accessToken!, family.familyId, {
                firstName: String(form.get("firstName")).trim(),
                lastName: String(form.get("lastName")).trim(),
                birthDate
            });
            setBirthDates(current => ({ ...current, [child.userId]: birthDate }));
            setSelectedChildId(child.userId);
            setShowChildForm(false);
            setReloadKey(k => k + 1);
        });
    };

    const submitRequest = () => {
        const child = children.find(c => c.userId === effectiveChildId);
        if (!child) return;
        void run(async () => {
            const request = await requestJoin(accessToken!, code, {
                childUserId: child.userId,
                childFirstName: child.firstName,
                childLastName: child.lastName,
                childBirthDate: birthDates[child.userId] ?? null
            });
            setDone(request);
        });
    };

    if (auth.isLoading) return <Card title="Laden…" />;

    if (!auth.isAuthenticated) {
        return (
            <Card title="Je bent uitgenodigd" sub="Log in of maak een account om je kind in te schrijven voor een kamp.">
                <p className="join-code">Code <strong>{code.toUpperCase()}</strong></p>
                <button type="button" className="btn btn-primary join-wide"
                    onClick={() => void auth.signinRedirect({ state: { returnTo: `/join/${code}` } })}>
                    Inloggen of account maken
                </button>
            </Card>
        );
    }

    if (loadError) return <Card title="Er ging iets mis"><div className="alert" role="alert">{loadError}</div></Card>;
    if (!data) return <Card title="Kamp laden…" />;

    const { preview, me } = data;
    const campInfo = (
        <div className="join-camp">
            <p className="join-camp-name">{preview.campName}</p>
            <p className="join-camp-meta">
                {[formatPeriod(preview.startDate, preview.endDate), preview.location, formatAges(preview.ageMin, preview.ageMax)].filter(Boolean).join(" · ")}
            </p>
            {preview.description && <p className="join-camp-description">{preview.description}</p>}
        </div>
    );

    if (done) {
        return (
            <Card title="Aanvraag verstuurd" sub={`${done.childDisplayName} staat op de lijst. De leiding keurt de aanvraag goed; daarna zie je het kamp in KampConnect.`}>
                {campInfo}
            </Card>
        );
    }

    // Stap 1: profiel (eenmalig)
    if (!me) {
        return (
            <Card title="Over jou" sub="De leiding ziet wie het kind inschrijft.">
                {campInfo}
                <form className="join-form" onSubmit={submitProfile}>
                    <div className="field">
                        <label htmlFor="me-first">Voornaam</label>
                        <input id="me-first" name="firstName" className="text-input" required maxLength={100} autoComplete="given-name" />
                    </div>
                    <div className="field">
                        <label htmlFor="me-last">Achternaam</label>
                        <input id="me-last" name="lastName" className="text-input" required maxLength={100} autoComplete="family-name" />
                    </div>
                    <div className="field">
                        <label htmlFor="me-birth">Geboortedatum</label>
                        <input id="me-birth" name="birthDate" type="date" className="text-input" required autoComplete="bday" />
                    </div>
                    {error && <div className="alert" role="alert">{error}</div>}
                    <button type="submit" className="btn btn-primary join-wide" disabled={busy}>{busy ? "Bewaren…" : "Verder"}</button>
                </form>
            </Card>
        );
    }

    // Stap 2: kind kiezen of toevoegen, aanvraag versturen
    return (
        <Card title="Kind inschrijven" sub="Kies wie er meegaat. De leiding keurt de aanvraag daarna goed.">
            {campInfo}

            {children.length > 0 && (
                <fieldset className="join-children">
                    <legend>Wie gaat er mee?</legend>
                    {children.map(child => (
                        <label key={child.userId} className="join-child">
                            <input type="radio" name="child" value={child.userId}
                                checked={effectiveChildId === child.userId}
                                onChange={() => setSelectedChildId(child.userId)} />
                            {child.firstName} {child.lastName}
                        </label>
                    ))}
                </fieldset>
            )}

            {childFormOpen ? (
                <form className="join-form" onSubmit={submitChild}>
                    <p className="join-form-title">{children.length > 0 ? "Ander kind toevoegen" : "Je kind"}</p>
                    <div className="field">
                        <label htmlFor="child-first">Voornaam</label>
                        <input id="child-first" name="firstName" className="text-input" required maxLength={100} />
                    </div>
                    <div className="field">
                        <label htmlFor="child-last">Achternaam</label>
                        <input id="child-last" name="lastName" className="text-input" required maxLength={100} defaultValue={me.lastName} />
                    </div>
                    <div className="field">
                        <label htmlFor="child-birth">Geboortedatum</label>
                        <input id="child-birth" name="birthDate" type="date" className="text-input" required />
                    </div>
                    <div className="join-form-actions">
                        {children.length > 0 && (
                            <button type="button" className="btn btn-ghost" onClick={() => setShowChildForm(false)} disabled={busy}>Annuleren</button>
                        )}
                        <button type="submit" className="btn btn-soft" disabled={busy}>{busy ? "Toevoegen…" : "Kind toevoegen"}</button>
                    </div>
                </form>
            ) : (
                <button type="button" className="btn btn-ghost join-wide" onClick={() => setShowChildForm(true)} disabled={busy}>
                    + Ander kind toevoegen
                </button>
            )}

            {error && <div className="alert join-error" role="alert">{error}</div>}

            {children.length > 0 && (
                <button type="button" className="btn btn-primary join-wide" onClick={submitRequest}
                    disabled={busy || !effectiveChildId}>
                    {busy ? "Versturen…" : "Aanvraag versturen"}
                </button>
            )}
        </Card>
    );
};

export default JoinPage;
