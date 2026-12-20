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
