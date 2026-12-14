import { useEffect, useState } from 'react';

export interface ServiceOrderWork {
    id: number;
    description: string;
    technician?: string;
    technicianId?: number | null;
    estimatedTimeHours?: number;
    actualTimeHours?: number | null;
    measuredSeconds?: number | null;
    runningSince?: string | null;
    sessions?: Array<{ id: number; startedAt: string; endedAt?: string | null; pauseReason?: string | null }>;
    laborCost: number;
    taxRate: number;
    payer: string;
    addsToCustomerTotal: boolean;
    serviceType: string;
    status: string;
}

export type WorkStatusAction = 'PENDIENTE' | 'EN_PROCESO' | 'EN_PAUSA' | 'REALIZADO';

interface Props {
    works: ServiceOrderWork[];
    disabled: boolean;
    money: (amount: number) => string;
    onChange: (work: ServiceOrderWork, status: WorkStatusAction) => void;
}

const elapsedLabel = (seconds: number) => [
    Math.floor(seconds / 3600),
    Math.floor(seconds / 60) % 60,
    seconds % 60,
].map(part => String(part).padStart(2, '0')).join(':');

export function ServiceOrderWorkTable({ works, disabled, money, onChange }: Props) {
    const [now, setNow] = useState(() => Date.now());
    const hasRunning = works.some(work => !!work.runningSince);
    useEffect(() => {
        if (!hasRunning) return;
        const interval = window.setInterval(() => setNow(Date.now()), 1000);
        return () => window.clearInterval(interval);
    }, [hasRunning]);

    return (
        <div className="overflow-x-auto">
            <table className="min-w-full text-sm">
                <thead className="border-b border-slate-200 text-left text-xs font-bold uppercase text-slate-500">
                    <tr>
                        <th className="px-3 py-3">Servicio</th>
                        <th className="px-3 py-3">Técnico</th>
                        <th className="px-3 py-3">Pagador</th>
                        <th className="px-3 py-3 text-right">Precio</th>
                        <th className="px-3 py-3 text-right">IVA</th>
                        <th className="px-3 py-3 text-right">Total</th>
                        <th className="px-3 py-3">Tiempo real</th>
                        <th className="px-3 py-3">Estado</th>
                    </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                    {works.map(work => {
                        const runningSeconds = work.runningSince
                            ? Math.max(0, Math.floor((now - Date.parse(work.runningSince)) / 1000))
                            : 0;
                        const pauses = work.sessions?.filter(session => !!session.pauseReason) ?? [];
                        const manual = work.measuredSeconds == null && (work.actualTimeHours ?? 0) > 0;
                        const action = (status: WorkStatusAction, text: string) => (
                            <button type="button" disabled={disabled} onClick={() => onChange(work, status)}
                                className="rounded-md border border-slate-200 bg-white px-2.5 py-1 text-xs font-bold text-blue-700 hover:bg-blue-50 disabled:opacity-50">
                                {text}
                            </button>
                        );
                        return (
                            <tr key={work.id}>
                                <td className="px-3 py-3 font-semibold text-slate-900">{work.description}</td>
                                <td className="px-3 py-3 text-slate-600">{work.technician || 'Sin asignar'}</td>
                                <td className="px-3 py-3 text-slate-600">{work.payer}</td>
                                <td className="px-3 py-3 text-right font-semibold">{money(work.laborCost)}</td>
                                <td className="px-3 py-3 text-right text-slate-600">{work.taxRate}%</td>
                                <td className="px-3 py-3 text-right font-bold">{money(work.laborCost * (1 + work.taxRate / 100))}</td>
                                <td className="px-3 py-3 whitespace-nowrap tabular-nums">
                                    {work.measuredSeconds != null
                                        ? elapsedLabel(work.measuredSeconds + runningSeconds)
                                        : work.actualTimeHours != null
                                            ? `${work.actualTimeHours.toLocaleString('es-CO')} h (manual)`
                                            : '—'}
                                </td>
                                <td className="px-3 py-3">
                                    <span className="text-xs font-semibold text-slate-600">{work.status.replace('_', ' ')}</span>
                                    {pauses.length > 0 && (
                                        <details className="my-1 text-xs text-slate-600">
                                            <summary className="cursor-pointer">{pauses.length} {pauses.length === 1 ? 'pausa' : 'pausas'}</summary>
                                            <ul className="mt-1 list-disc space-y-1 pl-4">
                                                {pauses.map(pause => <li key={pause.id} className="break-words">{pause.pauseReason}</li>)}
                                            </ul>
                                        </details>
                                    )}
                                    <div className="mt-1 flex flex-wrap gap-1.5">
                                        {work.status === 'PENDIENTE' && action(manual ? 'REALIZADO' : 'EN_PROCESO', manual ? 'Finalizar' : 'Iniciar')}
                                        {work.status === 'EN_PROCESO' && (
                                            work.runningSince ? action('EN_PAUSA', 'Pausar') : !manual && action('EN_PROCESO', 'Iniciar cronómetro')
                                        )}
                                        {work.status === 'EN_PAUSA' && action('EN_PROCESO', 'Reanudar')}
                                        {(work.status === 'EN_PROCESO' || work.status === 'EN_PAUSA') && action('REALIZADO', 'Finalizar')}
                                        {work.status === 'REALIZADO' && action('PENDIENTE', 'Reabrir')}
                                    </div>
                                </td>
                            </tr>
                        );
                    })}
                    {works.length === 0 && <tr><td colSpan={8} className="px-3 py-8 text-center text-slate-500">No hay trabajos registrados.</td></tr>}
                </tbody>
            </table>
        </div>
    );
}
