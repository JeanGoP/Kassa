const ruralFields = ['corregimiento', 'vereda', 'finca'] as const;
export type RuralAddress = Record<typeof ruralFields[number], string>;

type ParsedAddress = { kind: 'urban'; street: string; neighborhood: string }
    | { kind: 'rural'; locality: RuralAddress };

const taggedSeparator = /("(?:\\.|[^"\\])*")|,\s*(?=(?:CORREGIMIENTO|VEREDA|FINCA|BARRIO)\s)/gi;

function splitTaggedAddress(value: string) {
    const parts: string[] = [];
    let start = 0;
    for (const match of value.matchAll(taggedSeparator)) {
        if (match[1]) continue;
        parts.push(value.slice(start, match.index).trim());
        start = match.index + match[0].length;
    }
    parts.push(value.slice(start).trim());
    return parts;
}

function taggedValue(part: string, label: string) {
    const match = /^(CORREGIMIENTO|VEREDA|FINCA|BARRIO)\s+(.+)$/i.exec(part);
    if (!match || match[1].toUpperCase() !== label) return '';
    const value = match[2];
    if (value.startsWith('"') && value.endsWith('"')) {
        try {
            const decoded = JSON.parse(value);
            if (typeof decoded === 'string') return decoded;
        } catch {
            return value;
        }
    }
    return value;
}

export function parseColombianAddress(address = ''): ParsedAddress {
    const parts = splitTaggedAddress(address);
    const locality: RuralAddress = { corregimiento: '', vereda: '', finca: '' };
    const distinctRuralFields = new Set<string>();
    for (const part of parts) {
        const field = ruralFields.find(name => taggedValue(part, name.toUpperCase()));
        if (!field || distinctRuralFields.has(field)) break;
        locality[field] = taggedValue(part, field.toUpperCase());
        distinctRuralFields.add(field);
    }
    if (distinctRuralFields.size === parts.length) return { kind: 'rural', locality };

    const neighborhood = parts.length === 2 ? taggedValue(parts[1], 'BARRIO') : '';
    return { kind: 'urban', street: neighborhood ? parts[0] : address.trim(), neighborhood };
}

export function parseUrbanStreet(street: string) {
    const pattern = /^(?<viaType>CL|KR|DG|TV|AV|AC|AK|BL|CQ|VT|VI) (?<viaNumber>[^\s#-]+)(?: (?<viaLetter>[A-Z]))?(?: (?<viaBis>BIS))?(?: (?<viaCardinal>SUR|ESTE))?(?: #(?: (?<crossNumber>[^\s-]+))?(?: (?<crossLetter>[A-Z]))?(?: (?<crossCardinal>SUR|ESTE))?)?(?: - (?<plateNumber>\S+))?(?: (?<complementType>AP|CS|LC|OF|BG|LO|PI|UN|TO|MZ|IN) (?<complementValue>.+))?$/i;
    return pattern.exec(street)?.groups;
}

function formatTaggedValue(label: string, value: string) {
    const text = value.trim();
    if (!text) return '';
    const formatted = /[,"]/.test(text) ? JSON.stringify(text) : text;
    return `${label} ${formatted}`;
}

export function formatRuralAddress(address: RuralAddress) {
    return ruralFields.map(field => formatTaggedValue(field.toUpperCase(), address[field])).filter(Boolean).join(', ');
}

export function formatUrbanAddress(street: string, neighborhood: string) {
    if (!street.trim()) return '';
    return [street.trim(), formatTaggedValue('BARRIO', neighborhood)].filter(Boolean).join(', ');
}
