export interface Tenant {
    tenantId: number;
    tenantName: string;
    tenantSlug: string | null;
}

export interface tenantCreateRequest {
    name: string;
    slug: string | null;
    primaryEmail: string;
}

export interface TenantDetails {
    tenantId: number;
    tenantName: string;
    tenantSlug: string | null;
}

// ---------- Camp-service (zie api/04. Camp Service) ----------

/** Status uit de Camp-service; "gepubliceerd" staat daar los van (isPublished). */
export type CampStatus = "concept" | "active" | "passed" | "archived";

export interface Camp {
    campId: string;
    name: string;
    description: string | null;
    location: string | null;
    /** yyyy-MM-dd */
    startDate: string;
    /** yyyy-MM-dd */
    endDate: string;
    ageMin: number | null;
    ageMax: number | null;
    status: CampStatus;
    isPublished: boolean;
    publishedAt: string | null;
    createdAt: string;
    updatedAt: string | null;
}

export interface Page<T> {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
}

export interface CampCreateRequest {
    name: string;
    description: string | null;
    location: string | null;
    startDate: string;
    endDate: string;
    ageMin: number | null;
    ageMax: number | null;
}

export interface Group {
    groupId: string;
    campId: string;
    name: string;
    ageMin: number | null;
    ageMax: number | null;
}

export interface GroupCreateRequest {
    name: string;
    ageMin: number | null;
    ageMax: number | null;
}

export interface Participant {
    participantId: string;
    childUserId: string;
    displayName: string | null;
    groupId: string | null;
    joinedAt: string;
    isActive: boolean;
}

export type StaffRole = "camp_leader" | "animator";

export interface StaffAssignment {
    staffAssignmentId: string;
    staffUserId: string;
    displayName: string | null;
    groupId: string | null;
    staffRole: StaffRole;
    assignedAt: string;
}

/** Voor wie een kampcode bedoeld is. */
export type InviteCodePurpose = "guardian" | "staff";

/** Kampcode (QR) om bij een kamp aan te sluiten. isActive berekent de backend. */
export interface InviteCode {
    inviteCodeId: string;
    campId: string;
    purpose: InviteCodePurpose;
    /** 8 tekens in hoofdletters, zonder 0/O/1/I/L */
    code: string;
    createdAt: string;
    expiresAt: string;
    maxUses: number | null;
    useCount: number;
    revokedAt: string | null;
    isActive: boolean;
}

export interface InviteCodeCreateRequest {
    purpose: InviteCodePurpose;
    /** Leeg = één jaar geldig */
    expiresAt?: string | null;
    /** Leeg = onbeperkt */
    maxUses?: number | null;
}

/** Wat een ouder over een kamp ziet vóór de aanvraag. */
export interface InvitePreview {
    campId: string;
    campName: string;
    description: string | null;
    location: string | null;
    /** yyyy-MM-dd */
    startDate: string;
    /** yyyy-MM-dd */
    endDate: string;
    ageMin: number | null;
    ageMax: number | null;
}

export type JoinRequestStatus = "pending" | "approved" | "rejected";

/** Aanvraag van een ouder via een kampcode. */
export interface JoinRequest {
    joinRequestId: string;
    campId: string;
    guardianUserId: string;
    childUserId: string;
    childDisplayName: string;
    childBirthDate: string | null;
    status: JoinRequestStatus;
    requestedAt: string;
    decidedAt: string | null;
    participantId: string | null;
}

export interface JoinRequestCreateRequest {
    childUserId: string;
    childFirstName: string;
    childLastName: string;
    /** yyyy-MM-dd */
    childBirthDate: string | null;
}

// ---------- User-service (profiel en gezin) ----------

export interface UserProfile {
    userId: string;
    authUserId: string | null;
    firstName: string;
    lastName: string;
    birthDate: string;
    preferredLanguage: string;
}

export interface Family {
    familyId: string;
    name: string;
    inviteEnabled: boolean;
    /** 1 = guardian, 2 = child (getallen: de User-service stuurt enums als getal) */
    myRole: number;
}

export interface FamilyMember {
    familyMemberId: number;
    userId: string;
    firstName: string;
    lastName: string;
    /** 1 = guardian, 2 = child */
    roleType: number;
    /** 1 = pending, 2 = active, 3 = rejected, 4 = removed */
    status: number;
    isPrimaryContact: boolean;
    requestedAt: string | null;
}
