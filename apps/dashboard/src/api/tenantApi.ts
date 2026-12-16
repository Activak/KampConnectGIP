import type { tenantCreateRequest } from './types';

export async function createTenant(accestoken: string, request: tenantCreateRequest){
    const response = await fetch(`${import.meta.env.VITE_API_URL}/tenant/api/tenants/create`, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${accestoken}`
        },
        body: JSON.stringify(request)
    });

    if (!response.ok) {
        throw new Error(`Failed to create tenant: ${response.statusText}`);
    }

    return response.json();

}
