import { ensureOk } from './apiError';
import type { Camp, CampCreateRequest, CampStatus, Group, GroupCreateRequest, Page, Participant, StaffAssignment } from './types';

const baseUrl = `${import.meta.env.VITE_API_URL}/camp/api/camps`;

function headers(accessToken: string) {
    return {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${accessToken}`
    };
}

/** Kampen van de actieve organisatie (tenant uit het token). Max. 100 per pagina. */
export async function getCamps(accessToken: string, page = 1, pageSize = 100): Promise<Page<Camp>> {
    const response = await fetch(`${baseUrl}?page=${page}&pageSize=${pageSize}`, {
        headers: headers(accessToken)
    });
    await ensureOk(response);
    return response.json();
}

/** Nieuw kamp; start altijd als concept en niet gepubliceerd. */
export async function createCamp(accessToken: string, request: CampCreateRequest): Promise<Camp> {
    const response = await fetch(baseUrl, {
        method: 'POST',
        headers: headers(accessToken),
        body: JSON.stringify(request)
    });
    await ensureOk(response);
    return response.json();
}

/** Groep in een kamp; Messaging maakt er automatisch een groepschat voor. */
export async function createGroup(accessToken: string, campId: string, request: GroupCreateRequest): Promise<Group> {
    const response = await fetch(`${baseUrl}/${campId}/groups`, {
        method: 'POST',
        headers: headers(accessToken),
        body: JSON.stringify(request)
    });
    await ensureOk(response);
    return response.json();
}

/** Eén kamp van de actieve organisatie. */
export async function getCamp(accessToken: string, campId: string): Promise<Camp> {
    const response = await fetch(`${baseUrl}/${campId}`, { headers: headers(accessToken) });
    await ensureOk(response);
    return response.json();
}

export async function getGroups(accessToken: string, campId: string): Promise<Group[]> {
    const response = await fetch(`${baseUrl}/${campId}/groups`, { headers: headers(accessToken) });
    await ensureOk(response);
    return response.json();
}

/** Actieve deelnemers (enkel leiding en organisatiebeheerders). */
export async function getParticipants(accessToken: string, campId: string): Promise<Participant[]> {
    const response = await fetch(`${baseUrl}/${campId}/participants`, { headers: headers(accessToken) });
    await ensureOk(response);
    return response.json();
}

/** Leiding die (nog) toegewezen is aan het kamp. */
export async function getStaff(accessToken: string, campId: string): Promise<StaffAssignment[]> {
    const response = await fetch(`${baseUrl}/${campId}/staff`, { headers: headers(accessToken) });
    await ensureOk(response);
    return response.json();
}

/** Kamp publiceren; 409 als het al gepubliceerd is. */
export async function publishCamp(accessToken: string, campId: string): Promise<Camp> {
    const response = await fetch(`${baseUrl}/${campId}/publish`, {
        method: 'POST',
        headers: headers(accessToken)
    });
    await ensureOk(response);
    return response.json();
}

/** Volgende stap in de levenscyclus (concept → active → passed → archived). */
export async function updateCampStatus(accessToken: string, campId: string, status: CampStatus): Promise<Camp> {
    const response = await fetch(`${baseUrl}/${campId}/status`, {
        method: 'PUT',
        headers: headers(accessToken),
        body: JSON.stringify({ status })
    });
    await ensureOk(response);
    return response.json();
}
