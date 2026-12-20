/** Fout van de API, met de Problem Details (RFC 7807) die de .NET-services teruggeven. */
export class ApiError extends Error {
    readonly status: number;
    readonly title: string | null;
    /** Validatiefouten per veld, bv. { Name: ["Required"] } */
    readonly errors: Record<string, string[]>;

    constructor(status: number, title: string | null, errors: Record<string, string[]> = {}) {
        super(title ?? `Request failed (${status})`);
        this.status = status;
        this.title = title;
        this.errors = errors;
    }
}

/** Gooit een ApiError als de response niet ok is; leest dan de Problem Details als die er zijn. */
export async function ensureOk(response: Response): Promise<void> {
    if (response.ok) return;

    let title: string | null = response.statusText || null;
    let errors: Record<string, string[]> = {};
    try {
        const problem = await response.json();
        title = problem.title ?? title;
        errors = problem.errors ?? {};
    } catch {
        // Geen JSON in de body: status en statusText volstaan
    }
    throw new ApiError(response.status, title, errors);
}
