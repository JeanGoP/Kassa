import catalog from '../data/divipola-dane.json';

export interface Department {
    id: string;
    name: string;
}

export interface City {
    id: string;
    departmentId: string;
    name: string;
    kind: string;
}

const byName = (first: { name: string }, second: { name: string }) =>
    first.name.localeCompare(second.name, 'es-CO');

export const departments: Department[] = [...catalog.departments].sort(byName);
export const cities: City[] = [...catalog.cities].sort(byName);
export const divipolaSource = catalog.source;
