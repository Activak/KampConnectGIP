import { useEffect, useState } from "react";
import { getCamps } from "../api/campApi";
import type { Camp } from "../api/types";

export function useCamps(accessToken: string | undefined) {
    const [camps, setCamps] = useState<Camp[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);

    useEffect(() => {
        if (!accessToken) return;
        getCamps(accessToken).then(result => {
            setCamps(result.items);
        }).catch(err => {
            setError(err instanceof Error ? err.message : "Failed to fetch camps");
        }).finally(() => setLoading(false));
    }, [accessToken]);

    return { camps, loading, error };
}
