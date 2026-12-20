import type { Camp } from "../api/types";

/** Weergavestatus zoals in Figma: "gepubliceerd" is een concept dat al zichtbaar is voor ouders. */
export type CampDisplayStatus = "concept" | "published" | "active" | "passed" | "archived";

export const campStatusLabels: Record<CampDisplayStatus, string> = {
    concept: "Concept",
    published: "Gepubliceerd",
    active: "Actief",
    passed: "Afgelopen",
    archived: "Gearchiveerd"
};

export function getDisplayStatus(camp: Camp): CampDisplayStatus {
    if (camp.status === "concept") return camp.isPublished ? "published" : "concept";
    return camp.status;
}

const dayMonthYear = new Intl.DateTimeFormat("nl-BE", { day: "numeric", month: "long", year: "numeric" });
const dayMonth = new Intl.DateTimeFormat("nl-BE", { day: "numeric", month: "long" });

/** "2026-07-05" → Date (lokaal, zonder tijdzoneverschuiving). */
function parseDate(value: string): Date {
    const [year, month, day] = value.split("-").map(Number);
    return new Date(year, month - 1, day);
}

/** Periode zoals in Figma: "5 – 12 juli 2026", "27 juni – 3 juli 2026" of over jaren heen voluit. */
export function formatPeriod(startDate: string, endDate: string): string {
    const start = parseDate(startDate);
    const end = parseDate(endDate);

    if (start.getTime() === end.getTime()) return dayMonthYear.format(start);

    if (start.getFullYear() === end.getFullYear()) {
        if (start.getMonth() === end.getMonth()) {
            return `${start.getDate()} – ${dayMonthYear.format(end)}`;
        }
        return `${dayMonth.format(start)} – ${dayMonthYear.format(end)}`;
    }
    return `${dayMonthYear.format(start)} – ${dayMonthYear.format(end)}`;
}

/** Leeftijden van een groep: "6 – 8 jaar", "vanaf 16 jaar", "tot 8 jaar" of "Alle leeftijden". */
export function formatAges(ageMin: number | null, ageMax: number | null): string {
    if (ageMin != null && ageMax != null) return `${ageMin} – ${ageMax} jaar`;
    if (ageMin != null) return `vanaf ${ageMin} jaar`;
    if (ageMax != null) return `tot ${ageMax} jaar`;
    return "Alle leeftijden";
}

/** Kleur van het bolletje per groep, in volgorde (de database bewaart geen kleur). */
export const groupColors = ["var(--accent-amber)", "var(--accent-sky)", "var(--accent-rose)", "var(--brand-600)", "var(--accent-coral)"];

/** "1 deelnemer" / "3 deelnemers" */
export function plural(count: number, singular: string, pluralForm: string): string {
    return `${count} ${count === 1 ? singular : pluralForm}`;
}

const numberWords = ["nul", "één", "twee", "drie", "vier", "vijf", "zes", "zeven", "acht", "negen", "tien"];

/** Kleine getallen voluit zoals in de Figma-teksten ("De vier groepschats"), grotere als cijfers. */
export function numberInWords(count: number): string {
    return numberWords[count] ?? String(count);
}
