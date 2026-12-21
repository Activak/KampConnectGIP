import { ensureOk } from './apiError';
import type { Family, FamilyMember, UserProfile } from './types';

const baseUrl = `${import.meta.env.VITE_API_URL}/user/api`;

/** In de User-service zijn enums getallen (FamilyRoleType, FamilyMemberStatus). */
export const FamilyRole = { Guardian: 1, Child: 2 } as const;
export const FamilyMemberState = { Pending: 1, Active: 2 } as const;

function headers(accessToken: string) {
    return {
        'Content-Type': 'application/json',
        Authorization: `Bearer ${accessToken}`
    };
}

/** Profiel van de ingelogde gebruiker, of null als er nog geen is. */
export async function getMe(accessToken: string): Promise<UserProfile | null> {
    const response = await fetch(`${baseUrl}/user/me`, { headers: headers(accessToken) });
    if (response.status === 404) return null;
    await ensureOk(response);
    return response.json();
}

/** Profiel aanmaken voor de ingelogde gebruiker (birthDate: yyyy-MM-dd). */
export async function createMe(accessToken: string, request: { firstName: string; lastName: string; birthDate: string; preferredLanguage: string }): Promise<UserProfile> {
    const response = await fetch(`${baseUrl}/user/create`, {
        method: 'POST',
        headers: headers(accessToken),
        body: JSON.stringify(request)
    });
    await ensureOk(response);
    return response.json();
}

/** Gezinnen waarvan de gebruiker lid is. */
export async function getFamilies(accessToken: string): Promise<Family[]> {
    const response = await fetch(`${baseUrl}/family`, { headers: headers(accessToken) });
    await ensureOk(response);
    return response.json();
}

export async function createFamily(accessToken: string, name: string): Promise<Family> {
    const response = await fetch(`${baseUrl}/family`, {
        method: 'POST',
        headers: headers(accessToken),
        body: JSON.stringify({ name })
    });
    await ensureOk(response);
    return response.json();
}

export async function getFamilyMembers(accessToken: string, familyId: string): Promise<FamilyMember[]> {
    const response = await fetch(`${baseUrl}/family/${familyId}/members`, { headers: headers(accessToken) });
    await ensureOk(response);
    return response.json();
}

/** Kind (zonder eigen login) toevoegen aan een gezin; birthDate: yyyy-MM-dd. */
export async function addChild(accessToken: string, familyId: string, request: { firstName: string; lastName: string; birthDate: string }): Promise<FamilyMember> {
    const response = await fetch(`${baseUrl}/family/${familyId}/children`, {
        method: 'POST',
        headers: headers(accessToken),
        body: JSON.stringify(request)
    });
    await ensureOk(response);
    return response.json();
}
