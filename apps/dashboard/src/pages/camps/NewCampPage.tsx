import { useState, type FormEvent } from "react";
import { useNavigate } from "react-router";
import { useAuth } from "react-oidc-context";
import { createCamp, createGroup } from "../../api/campApi";
import { ApiError } from "../../api/apiError";
import { usePageHeader } from "../../layouts/pageHeader";
import { formatAges, formatPeriod, groupColors } from "../../utils/campFormat";
import plusIcon from "../../assets/icons/plus.svg";
import downloadIcon32 from "../../assets/icons/download-32.svg";
import downloadIcon16 from "../../assets/icons/download-16.svg";
import "./NewCampPage.css";

/** Stappen van de wizard (W-Camp-New, W-Camp-Groups, W-Camp-Import, W-Camp-Review). */
const steps = [
    { label: "Details", sub: "kampdetails" },
    { label: "Groepen", sub: "groepen" },
    { label: "Deelnemers", sub: "deelnemers" },
    { label: "Controleren", sub: "controleren" }
];

interface CampDetails {
    name: string;
    startDate: string;
    endDate: string;
    location: string;
    description: string;
}

interface GroupDraft {
    key: number;
    name: string;
    ageMin: string;
    ageMax: string;
}

type DetailErrors = Partial<Record<keyof CampDetails, string>>;

/** Zelfde regels als de CampValidator in de backend, zodat je meteen feedback krijgt. */
function validateDetails(details: CampDetails): DetailErrors {
    const errors: DetailErrors = {};
    if (!details.name.trim()) errors.name = "Geef het kamp een naam.";
    else if (details.name.trim().length > 150) errors.name = "Maximaal 150 tekens.";
    if (!details.startDate) errors.startDate = "Kies een startdatum.";
    if (!details.endDate) errors.endDate = "Kies een einddatum.";
    else if (details.startDate && details.endDate < details.startDate) errors.endDate = "De einddatum ligt voor de startdatum.";
    if (details.location.trim().length > 200) errors.location = "Maximaal 200 tekens.";
    return errors;
}

function validateGroup(group: GroupDraft): string | null {
    if (!group.name.trim()) return "Geef de groep een naam.";
    if (group.name.trim().length > 100) return "Maximaal 100 tekens.";
    const min = group.ageMin === "" ? null : Number(group.ageMin);
    const max = group.ageMax === "" ? null : Number(group.ageMax);
    if ((min != null && min < 0) || (max != null && max < 0)) return "Leeftijden kunnen niet negatief zijn.";
    if (min != null && max != null && min > max) return "De minimumleeftijd is hoger dan de maximumleeftijd.";
    return null;
}

function toAge(value: string): number | null {
    return value === "" ? null : Number(value);
}

const NewCampPage = () => {
    const auth = useAuth();
    const navigate = useNavigate();
    const [step, setStep] = useState(0);
    const [furthestStep, setFurthestStep] = useState(0);
    const [details, setDetails] = useState<CampDetails>({ name: "", startDate: "", endDate: "", location: "", description: "" });
    const [detailErrors, setDetailErrors] = useState<DetailErrors>({});
    const [groups, setGroups] = useState<GroupDraft[]>([]);
    const [editing, setEditing] = useState<GroupDraft | null>(null);
    const [groupError, setGroupError] = useState<string | null>(null);
    const [submitting, setSubmitting] = useState(false);
    const [submitError, setSubmitError] = useState<string | null>(null);

    usePageHeader("Nieuw kamp", `Stap ${step + 1} van ${steps.length} · ${steps[step].sub}`);

    const goTo = (next: number) => {
        setStep(next);
        setFurthestStep(current => Math.max(current, next));
    };

    // ---------- Stap 1: details ----------
    const updateDetail = (field: keyof CampDetails, value: string) => {
        setDetails(current => ({ ...current, [field]: value }));
        setDetailErrors(current => ({ ...current, [field]: undefined }));
    };

    const submitDetails = (event: FormEvent) => {
        event.preventDefault();
        const errors = validateDetails(details);
        setDetailErrors(errors);
        if (Object.keys(errors).length === 0) goTo(1);
    };

    // ---------- Stap 2: groepen ----------
    const startNewGroup = () => {
        setGroupError(null);
        setEditing({ key: Date.now(), name: "", ageMin: "", ageMax: "" });
    };

    const saveGroup = () => {
        if (!editing) return;
        const error = validateGroup(editing);
        if (error) {
            setGroupError(error);
            return;
        }
        const group = { ...editing, name: editing.name.trim() };
        setGroups(current => current.some(g => g.key === group.key)
            ? current.map(g => g.key === group.key ? group : g)
            : [...current, group]);
        setEditing(null);
        setGroupError(null);
    };

    const removeGroup = (key: number) => {
        setGroups(current => current.filter(g => g.key !== key));
        setEditing(null);
        setGroupError(null);
    };

    // ---------- Stap 4: aanmaken ----------
    const submitCamp = async () => {
        const accessToken = auth.user?.access_token;
        if (!accessToken || submitting) return;

        setSubmitting(true);
        setSubmitError(null);

        let campId: string | null = null;
        try {
            const camp = await createCamp(accessToken, {
                name: details.name.trim(),
                description: details.description.trim() || null,
                location: details.location.trim() || null,
                startDate: details.startDate,
                endDate: details.endDate,
                ageMin: null,
                ageMax: null
            });
            campId = camp.campId;

            // Groepen na elkaar aanmaken; elke groep krijgt in Messaging een eigen groepschat.
            for (const group of groups) {
                await createGroup(accessToken, camp.campId, {
                    name: group.name,
                    ageMin: toAge(group.ageMin),
                    ageMax: toAge(group.ageMax)
                });
            }

            navigate(`/camps/${camp.campId}`);
        } catch (error) {
            const reason = error instanceof ApiError
                ? Object.values(error.errors).flat().join(", ") || error.title || error.message
                : error instanceof Error ? error.message : String(error);

            setSubmitError(campId
                ? `Het kamp is aangemaakt, maar niet alle groepen konden worden toegevoegd (${reason}). Je kunt ze later nog toevoegen.`
                : `Het kamp kon niet worden aangemaakt (${reason}).`);
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <>
            <ol className="wizard-steps" aria-label="Stappen">
                {steps.map((s, index) => (
                    <li key={s.label}>
                        <button type="button"
                            className={`wizard-step${index === step ? " is-current" : ""}`}
                            aria-current={index === step ? "step" : undefined}
                            disabled={index > furthestStep || submitting}
                            onClick={() => setStep(index)}>
                            <span className="wizard-step-number">{index + 1}</span>
                            <span className="wizard-step-label">{s.label}</span>
                        </button>
                    </li>
                ))}
            </ol>

            {step === 0 && (
                <form className="wizard-form" onSubmit={submitDetails} noValidate>
                    <div className="card camp-form">
                        <div className="field">
                            <label htmlFor="camp-name">Naam van het kamp</label>
                            <input id="camp-name" className="text-input" placeholder="Zomerkamp De Hoge Rielen" maxLength={150}
                                value={details.name} aria-invalid={!!detailErrors.name}
                                onChange={e => updateDetail("name", e.target.value)} />
                            {detailErrors.name && <p className="field-error">{detailErrors.name}</p>}
                        </div>
                        <div className="camp-form-dates">
                            <div className="field">
                                <label htmlFor="camp-start">Startdatum</label>
                                <input id="camp-start" type="date" className="text-input"
                                    value={details.startDate} aria-invalid={!!detailErrors.startDate}
                                    onChange={e => updateDetail("startDate", e.target.value)} />
                                {detailErrors.startDate && <p className="field-error">{detailErrors.startDate}</p>}
                            </div>
                            <div className="field">
                                <label htmlFor="camp-end">Einddatum</label>
                                <input id="camp-end" type="date" className="text-input" min={details.startDate || undefined}
                                    value={details.endDate} aria-invalid={!!detailErrors.endDate}
                                    onChange={e => updateDetail("endDate", e.target.value)} />
                                {detailErrors.endDate && <p className="field-error">{detailErrors.endDate}</p>}
                            </div>
                        </div>
                        <div className="field">
                            <label htmlFor="camp-location">Locatie</label>
                            <input id="camp-location" className="text-input" placeholder="Kasterlee" maxLength={200}
                                value={details.location} aria-invalid={!!detailErrors.location}
                                onChange={e => updateDetail("location", e.target.value)} />
                            {detailErrors.location
                                ? <p className="field-error">{detailErrors.location}</p>
                                : <p className="field-hint">Optioneel — verschijnt op uitnodigingen en in de app</p>}
                        </div>
                        <div className="field">
                            <label htmlFor="camp-description">Korte omschrijving</label>
                            <textarea id="camp-description" className="text-input"
                                placeholder="Waar gaat dit kamp over? Ouders zien dit in de uitnodiging."
                                value={details.description}
                                onChange={e => updateDetail("description", e.target.value)} />
                        </div>
                    </div>
                    <div className="actions">
                        <button type="button" className="btn btn-ghost" onClick={() => navigate("/camps")}>Annuleren</button>
                        <button type="submit" className="btn btn-primary">Volgende: groepen</button>
                    </div>
                </form>
            )}

            {step === 1 && (
                <>
                    <div className="card">
                        <div className="card-head">
                            <h2>Groepen</h2>
                            <p>Elke groep krijgt automatisch een eigen groepschat. Je kunt dit later nog aanpassen.</p>
                        </div>
                        {groups.map((group, index) => (
                            <div key={group.key}>
                                <div className="card-divider" />
                                {editing?.key === group.key
                                    ? <GroupEditor group={editing} error={groupError} onChange={setEditing}
                                        onSave={saveGroup} onCancel={() => { setEditing(null); setGroupError(null); }}
                                        onRemove={() => removeGroup(group.key)} />
                                    : (
                                        <div className="group-row">
                                            <span className="group-color" style={{ background: groupColors[index % groupColors.length] }} />
                                            <span className="group-text">
                                                <span className="group-name">{group.name}</span>
                                                <span className="group-ages">{formatAges(toAge(group.ageMin), toAge(group.ageMax))}</span>
                                            </span>
                                            <span className="group-count">0 deelnemers</span>
                                            <button type="button" className="btn btn-ghost btn-sm" disabled={editing != null}
                                                onClick={() => { setGroupError(null); setEditing({ ...group }); }}>
                                                Bewerken
                                            </button>
                                        </div>
                                    )}
                            </div>
                        ))}
                        {editing && !groups.some(g => g.key === editing.key) && (
                            <>
                                <div className="card-divider" />
                                <GroupEditor group={editing} error={groupError} onChange={setEditing}
                                    onSave={saveGroup} onCancel={() => { setEditing(null); setGroupError(null); }} />
                            </>
                        )}
                        <div className="card-divider" />
                        <button type="button" className="group-add" disabled={editing != null} onClick={startNewGroup}>
                            <img src={plusIcon} width={16} height={16} alt="" aria-hidden="true" />
                            Groep toevoegen
                        </button>
                    </div>
                    <div className="actions">
                        <button type="button" className="btn btn-ghost" onClick={() => setStep(0)}>Vorige</button>
                        <button type="button" className="btn btn-primary" disabled={editing != null} onClick={() => goTo(2)}>Volgende: deelnemers</button>
                    </div>
                </>
            )}

            {step === 2 && (
                <>
                    <div className="card import-card">
                        <div className="import-head">
                            <h2>Deelnemers toevoegen</h2>
                            <p>Deze stap is optioneel. Je kunt deelnemers ook later toevoegen of ze zichzelf laten aanmelden met een uitnodigingscode.</p>
                        </div>
                        {/* Importeren kan de Camp-service nog niet: daarom uitgeschakeld */}
                        <div className="dropzone" aria-disabled="true">
                            <span className="soon-badge">Binnenkort</span>
                            <img src={downloadIcon32} width={32} height={32} alt="" aria-hidden="true" />
                            <p className="dropzone-title">Sleep een CSV- of JSON-bestand hierheen</p>
                            <p className="dropzone-sub">Kolommen: voornaam, achternaam, geboortedatum, e-mail ouder, groep</p>
                            <span className="dropzone-template">
                                <img src={downloadIcon16} width={16} height={16} alt="" aria-hidden="true" />
                                Download een voorbeeldbestand
                            </span>
                        </div>
                        <p className="import-or">of</p>
                        <button type="button" className="btn btn-soft import-manual" disabled>Deelnemers handmatig toevoegen</button>
                    </div>
                    <div className="actions">
                        <button type="button" className="btn btn-ghost" onClick={() => setStep(1)}>Vorige</button>
                        <button type="button" className="btn btn-primary" onClick={() => goTo(3)}>Overslaan</button>
                    </div>
                </>
            )}

            {step === 3 && (
                <>
                    <div className="card review-card">
                        <div className="card-head review-head">
                            <h2>Klopt alles?</h2>
                            <p>Na aanmaken staat het kamp op Concept. Uitnodigingen kun je pas versturen zodra je publiceert.</p>
                        </div>
                        <ReviewRow label="Naam" value={details.name.trim()} />
                        <ReviewRow label="Periode" value={formatPeriod(details.startDate, details.endDate)} />
                        <ReviewRow label="Locatie" value={details.location.trim() || "—"} />
                        <ReviewRow label="Groepen" value={groups.length ? groups.map(g => g.name).join(", ") : "Nog geen groepen"} />
                        <ReviewRow label="Deelnemers" value="Later toe te voegen" />
                        <ReviewRow label="Kanalen" value={groups.length
                            ? `${groups.length} ${groups.length === 1 ? "groepschat wordt" : "groepschats worden"} automatisch aangemaakt`
                            : "Geen groepschats"} />
                    </div>
                    {submitError && <div className="alert" role="alert">{submitError}</div>}
                    <div className="actions">
                        <button type="button" className="btn btn-ghost" disabled={submitting} onClick={() => setStep(2)}>Vorige</button>
                        <button type="button" className="btn btn-primary" disabled={submitting} onClick={submitCamp}>
                            {submitting ? "Kamp aanmaken…" : "Kamp aanmaken"}
                        </button>
                    </div>
                </>
            )}
        </>
    );
};

export default NewCampPage;

/** Eén regel in "Klopt alles?" */
const ReviewRow = ({ label, value }: { label: string; value: string }) => (
    <>
        <div className="card-divider" />
        <div className="review-row">
            <span className="review-label">{label}</span>
            <span className="review-value">{value}</span>
        </div>
    </>
);

interface GroupEditorProps {
    group: GroupDraft;
    error: string | null;
    onChange: (group: GroupDraft) => void;
    onSave: () => void;
    onCancel: () => void;
    onRemove?: () => void;
}

/** Groep toevoegen of bewerken (staat niet in Figma: zelfde velden en knoppen als de rest van de wizard). */
const GroupEditor = ({ group, error, onChange, onSave, onCancel, onRemove }: GroupEditorProps) => (
    <div className="group-editor">
        <div className="group-editor-fields">
            <div className="field">
                <label htmlFor={`group-name-${group.key}`}>Naam</label>
                <input id={`group-name-${group.key}`} className="text-input" placeholder="Kapoenen" maxLength={100} autoFocus
                    value={group.name} onChange={e => onChange({ ...group, name: e.target.value })}
                    onKeyDown={e => { if (e.key === "Enter") { e.preventDefault(); onSave(); } }} />
            </div>
            <div className="field group-editor-age">
                <label htmlFor={`group-min-${group.key}`}>Vanaf (jaar)</label>
                <input id={`group-min-${group.key}`} className="text-input" type="number" min={0} inputMode="numeric"
                    value={group.ageMin} onChange={e => onChange({ ...group, ageMin: e.target.value })} />
            </div>
            <div className="field group-editor-age">
                <label htmlFor={`group-max-${group.key}`}>Tot (jaar)</label>
                <input id={`group-max-${group.key}`} className="text-input" type="number" min={0} inputMode="numeric"
                    value={group.ageMax} onChange={e => onChange({ ...group, ageMax: e.target.value })} />
            </div>
        </div>
        {error && <p className="field-error" role="alert">{error}</p>}
        <div className="group-editor-actions">
            {onRemove && <button type="button" className="btn btn-ghost btn-sm group-remove" onClick={onRemove}>Verwijderen</button>}
            <span className="group-editor-space" />
            <button type="button" className="btn btn-ghost btn-sm" onClick={onCancel}>Annuleren</button>
            <button type="button" className="btn btn-primary btn-sm" onClick={onSave}>Opslaan</button>
        </div>
    </div>
);
