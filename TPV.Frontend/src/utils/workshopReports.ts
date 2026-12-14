const orderTypes: Record<string, string> = {
    GARANTIA: 'Garantía',
    REVISION_GARANTIA: 'Revisión de garantía',
    MANTENIMIENTO_PROGRAMADO: 'Mantenimiento programado',
    REPARACION: 'Reparación',
    RETORNO: 'Retorno',
    OTRO: 'Otro',
};

export const orderTypeOptions = Object.entries(orderTypes);
export const orderTypeLabel = (value: string) => value === 'SIN_TIPO'
    ? 'Sin tipo'
    : orderTypeOptions.find(([type]) => type === value)?.[1] ?? value;

export function downloadReport(blob: Blob, filename: string) {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
}
