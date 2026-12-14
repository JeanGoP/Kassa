export const serviceOrderWorkTypes = [
    { value: 'CORRECTIVO', label: 'Correctivo' },
    { value: 'PREVENTIVO', label: 'Preventivo' },
    { value: 'REVISION_PLAN', label: 'Revisión del plan' },
    { value: 'GARANTIA', label: 'Garantía' },
    { value: 'RETRABAJO', label: 'Retrabajo' },
    { value: 'ALISTAMIENTO', label: 'Alistamiento' }
] as const;

export type ServiceOrderWorkType = typeof serviceOrderWorkTypes[number]['value'];
export type ServiceOrderPayer = 'CLIENTE' | 'FABRICA' | 'INTERNO';

export interface ServiceOrderPayerRule {
    serviceType: ServiceOrderWorkType;
    workPayer: ServiceOrderPayer;
    workAddsToCustomerTotal: boolean;
    partPayer: ServiceOrderPayer;
    partAddsToCustomerTotal: boolean;
}

export const serviceOrderPayers: { value: ServiceOrderPayer; label: string }[] = [
    { value: 'CLIENTE', label: 'Cliente' },
    { value: 'FABRICA', label: 'Fábrica' },
    { value: 'INTERNO', label: 'Interno' }
];
