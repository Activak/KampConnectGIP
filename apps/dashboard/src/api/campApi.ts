import { ensureOk } from './apiError';
import type { Camp, CampCreateRequest, CampStatus, Group, GroupCreateRequest, InviteCode, InviteCodeCreateRequest, InvitePreview, JoinRequest, JoinRequestCreateRequest, Page, Participant, StaffAssignment } from './types';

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

/** Alle kampcodes van een kamp, nieuwste eerst (enkel leiding en organisatiebeheerders). */
export async function getInviteCodes(accessToken: string, campId: string): Promise<InviteCode[]> {
    const response = await fetch(`${baseUrl}/${campId}/invite-codes`, { headers: headers(accessToken) });
    await ensureOk(response);
    return response.json();
}

/** Nieuwe kampcode; een actieve code met hetzelfde doel wordt ingetrokken. 409 als het kamp afgelopen is. */
export async function createInviteCode(accessToken: string, campId: string, request: InviteCodeCreateRequest): Promise<InviteCode> {
    const response = await fetch(`${baseUrl}/${campId}/invite-codes`, {
        method: 'POST',
        headers: headers(accessToken),
        body: JSON.stringify(request)
    });
    await ensureOk(response);
    return response.json();
}

/** Kampcode intrekken: de QR-code en de link werken daarna niet meer. */
export async function revokeInviteCode(accessToken: string, campId: string, inviteCodeId: string): Promise<InviteCode> {
    const response = await fetch(`${baseUrl}/${campId}/invite-codes/${inviteCodeId}/revoke`, {
        method: 'POST',
        headers: headers(accessToken)
    });
    await ensureOk(response);
    return response.json();
}

// ---------- Inschrijven via een kampcode ----------

const joinUrl = `${import.meta.env.VITE_API_URL}/camp/api/join`;

/** Kamp bij een code (voor ouders, zonder organisatie in het token). 404 = code werkt niet (meer). */
export async function getInvitePreview(accessToken: string, code: string): Promise<InvitePreview> {
    const response = await fetch(`${joinUrl}/${encodeURIComponent(code)}`, { headers: headers(accessToken) });
    await ensureOk(response);
    return response.json();
}

/** Aanvraag om een kind in te schrijven; de leiding keurt goed of weigert. */
export async function requestJoin(accessToken: string, code: string, request: JoinRequestCreateRequest): Promise<JoinRequest> {
    const response = await fetch(`${joinUrl}/${encodeURIComponent(code)}`, {
        method: 'POST',
        headers: headers(accessToken),
        body: JSON.stringify(request)
    });
    await ensureOk(response);
    return response.json();
}

/** Openstaande aanvragen van een kamp (leiding en organisatiebeheerders). */
export async function getJoinRequests(accessToken: string, campId: string): Promise<JoinRequest[]> {
    const response = await fetch(`${baseUrl}/${campId}/join-requests`, { headers: headers(accessToken) });
    await ensureOk(response);
    return response.json();
}

/** Goedkeuren: het kind komt in de gekozen groep en de ouder krijgt toegang. */
export async function approveJoinRequest(accessToken: string, campId: string, joinRequestId: string, groupId: string): Promise<JoinRequest> {
    const response = await fetch(`${baseUrl}/${campId}/join-requests/${joinRequestId}/approve`, {
        method: 'POST',
        headers: headers(accessToken),
        body: JSON.stringify({ groupId })
    });
    await ensureOk(response);
    return response.json();
}

export async function rejectJoinRequest(accessToken: string, campId: string, joinRequestId: string): Promise<JoinRequest> {
    const response = await fetch(`${baseUrl}/${campId}/join-requests/${joinRequestId}/reject`, {
        method: 'POST',
        headers: headers(accessToken)
    });
    await ensureOk(response);
    return response.json();
}
