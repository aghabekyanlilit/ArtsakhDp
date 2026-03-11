export class FilterUtils {
    static getActiveFiltersCount(queryParams: any): number {
        if (!queryParams) return 0;

        const nonFilterParams = ['pageNumber', 'pageSize', 'status', 'tab', 'verificationStatus'];

        const filterKeys = Object.keys(queryParams).filter((key) => {
            if (nonFilterParams.includes(key)) return false;
            const value = queryParams[key];
            return value !== null && value !== undefined && value !== '' && value !== 'null';
        });

        if (filterKeys.length === 0) return 0;

        const groups = new Set<string>();

        filterKeys.forEach(key => {
            let normalizedKey = key.toLowerCase();
            let baseKey = normalizedKey;
            const value = queryParams[key];

            // Handle common range prefixes
            if (normalizedKey.startsWith('min')) baseKey = normalizedKey.slice(3) || normalizedKey;
            else if (normalizedKey.startsWith('max')) baseKey = normalizedKey.slice(3) || normalizedKey;
            else if (normalizedKey.startsWith('from') && normalizedKey.length > 4) baseKey = normalizedKey.slice(4);
            else if (normalizedKey.startsWith('to') && normalizedKey.length > 2) baseKey = normalizedKey.slice(2);
            else if (normalizedKey.startsWith('start') && normalizedKey.length > 5) baseKey = normalizedKey.slice(5);
            else if (normalizedKey.startsWith('end') && normalizedKey.length > 3) baseKey = normalizedKey.slice(3);

            // Handle common range suffixes (can be combined with prefixes, so we check baseKey)
            if (baseKey.endsWith('start')) baseKey = baseKey.substring(0, baseKey.length - 5);
            else if (baseKey.endsWith('end')) baseKey = baseKey.substring(0, baseKey.length - 3);
            else if (baseKey.endsWith('from')) baseKey = baseKey.substring(0, baseKey.length - 4);
            else if (baseKey.endsWith('to')) baseKey = baseKey.substring(0, baseKey.length - 2);

            // Handle special cases
            if (key === 'showBaseOnly' && (value === 'false' || value === false)) return;

            groups.add(baseKey);
        });

        return groups.size;
    }

    static isFilteringActive(queryParams: any): boolean {
        return this.getActiveFiltersCount(queryParams) > 0;
    }
}
