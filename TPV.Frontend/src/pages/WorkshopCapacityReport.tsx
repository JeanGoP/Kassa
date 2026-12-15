import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { isAxiosError } from 'axios';
import { Download, Plus, Trash } from 'lucide-react';
import api from '../api/axios';
import { downloadReport, orderTypeLabel, orderTypeOptions } from '../utils/workshopReports';

interface CapacityOptions {
    points: { id: number; name: string }[];
    utilizationTargetPercent: number;
    baysPerTechnician: number;
}

interface DemandLine { serviceType: string; expectedServices: number; standardHours: number }
interface DemandInput { id: number; serviceType: string; expectedServices: string; standardHours: string }
interface CapacityRequest {
    branchId: number;
    start: string;
    end: string;
    utilizationTargetPercent: number | null;
    baysPerTechnician: number | null;
    demand: DemandLine[];
}

interface CapacityReport {
    branchId: number;
    branchName: string;
    start: string;
    end: string;
    utilizationTargetPercent: number;
    baysPerTechnician: number;
    demandHours: number;
    scheduledTechnicians: number;
    scheduledHours: number;
    availableHours: number;
    averageAvailableHours: number | null;
    effectiveHoursPerTechnician: number | null;
    techniciansEquivalent: number | null;
    baysEquivalent: number | null;
    techniciansNeeded: number | null;
    baysNeeded: number | null;
    concentrationPercent: number | null;
    orderCount: number;
    topTechnicianName: string | null;
    topTechnicianOrders: number;
    demand: (DemandLine & { expectedHours: number })[];
    orders: {
        id: number;
        orderNumber: string;
        intakeDateTime: string;
        brand: string;
        model: string;
        orderType: string;
        technicianName: string | null;
    }[];
    availability: { technicianId: number; technicianName: string; scheduledHours: number; availableHours: number }[];
}

const endpoint = '/reports/workshop-capacity';
const excelContentType = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';
const maxDays = 93;
const maxDemandLines = 50;
const ordersPerPage = 15;
const control = 'w-full min-w-0 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-800 focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:bg-slate-50';
const panel = 'rounded-xl border border-slate-200 bg-white p-4 shadow-sm';
const secondaryButton = 'inline-flex items-center justify-center gap-2 rounded-lg border border-slate-300 px-3 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50';
const label = 'block space-y-1 text-sm font-medium text-slate-700';
const numberFormat = new Intl.NumberFormat('es-CO', { maximumFractionDigits: 2 });
const equivalentFormat = new Intl.NumberFormat('es-CO', { maximumFractionDigits: 4 });
const dateFormat = new Intl.DateTimeFormat('es-CO', { dateStyle: 'short', timeZone: 'UTC' });
const dateTimeFormat = new Intl.DateTimeFormat('es-CO', { dateStyle: 'short', timeStyle: 'short', timeZone: 'UTC', hourCycle: 'h23' });
const colombiaCalendar = new Intl.DateTimeFormat('es-CO', {
    year: 'numeric', month: '2-digit', day: '2-digit', timeZone: 'America/Bogota',
});

const integer = (value: number) => numberFormat.format(value);
const metric = (value: number | null, unit = '') => value === null ? 'Sin base' : `${numberFormat.format(value)}${unit}`;
const hours = (value: number | null) => metric(value, ' h');
const equivalent = (value: number | null) => value === null ? undefined : `Equivalente ${equivalentFormat.format(value)}`;
const dateValue = (value: string) => Date.parse(`${value}T00:00:00Z`);
const date = (value: string) => dateFormat.format(dateValue(value));
const intakeDate = (value: string) => dateTimeFormat.format(Date.parse(`${value.slice(0, 19)}Z`));
const localToday = () => {
    const parts = colombiaCalendar.formatToParts(new Date());
    return ['year', 'month', 'day'].map(type => parts.find(part => part.type === type)?.value).join('-');
};
const blankLine = (id: number): DemandInput => ({ id, serviceType: '', expectedServices: '', standardHours: '' });
const validRange = (value: number, min: number, max: number) => Number.isFinite(value) && value >= min && value <= max;

function reportError(error: unknown, fallback: string) {
    if (!isAxiosError<{ message?: string }>(error)) return fallback;
    if (error.response?.status === 403) return 'Tu usuario no tiene acceso al informe o al punto seleccionado.';
    return error.response?.data?.message || fallback;
}

const WorkshopCapacityReport = () => {
    const [start, setStart] = useState(() => `${localToday().slice(0, 7)}-01`);
    const [end, setEnd] = useState(localToday);
    const [branchId, setBranchId] = useState('');
    const [utilization, setUtilization] = useState('');
    const [bays, setBays] = useState('');
    const [demand, setDemand] = useState<DemandInput[]>([blankLine(0)]);
    const nextDemandId = useRef(1);
    const [options, setOptions] = useState<CapacityOptions | null>(null);
    const [optionsError, setOptionsError] = useState('');
    const [optionsAttempt, setOptionsAttempt] = useState(0);
    const [result, setResult] = useState<{ request: CapacityRequest; report: CapacityReport } | null>(null);
    const [calculating, setCalculating] = useState(false);
    const [exporting, setExporting] = useState(false);
    const [error, setError] = useState('');
    const [exportError, setExportError] = useState('');
    const [orderPage, setOrderPage] = useState(0);

    useEffect(() => {
        const controller = new AbortController();
        setOptionsError('');
        void api.get<CapacityOptions>(`${endpoint}/options`, { signal: controller.signal })
            .then(({ data }) => {
                setOptions(data);
                setBranchId(data.points[0] ? String(data.points[0].id) : '');
                setUtilization(String(data.utilizationTargetPercent));
                setBays(String(data.baysPerTechnician));
            })
            .catch(cause => {
                if (!controller.signal.aborted) setOptionsError(reportError(cause, 'No se pudieron cargar los puntos y parámetros.'));
            });
        return () => controller.abort();
    }, [optionsAttempt]);

    const updateLine = (id: number, changes: Partial<Omit<DemandInput, 'id'>>) => {
        setDemand(lines => lines.map(line => line.id === id ? { ...line, ...changes } : line));
    };

    const calculate = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setError('');
        const days = (dateValue(end) - dateValue(start)) / 86_400_000 + 1;
        if (!branchId || !validRange(days, 1, maxDays)) {
            setError(`Selecciona un punto y un período de hasta ${maxDays} días, con la fecha final igual o posterior a la inicial.`);
            return;
        }

        const utilizationTargetPercent = utilization === '' ? null : Number(utilization);
        const baysPerTechnician = bays === '' ? null : Number(bays);
        if ((utilizationTargetPercent !== null && !validRange(utilizationTargetPercent, 0.01, 100)) ||
            (baysPerTechnician !== null && !validRange(baysPerTechnician, 0.01, 100))) {
            setError('La utilización objetivo y las bahías por técnico deben estar entre 0,01 y 100.');
            return;
        }

        const demandLines: DemandLine[] = [];
        for (const [index, row] of demand.entries()) {
            const serviceType = row.serviceType.trim();
            if (!serviceType && row.expectedServices === '' && row.standardHours === '') continue;
            const expectedServices = Number(row.expectedServices);
            const standardHours = Number(row.standardHours);
            if (!serviceType || serviceType.length > 100 || row.expectedServices === '' || !Number.isInteger(expectedServices) ||
                !validRange(expectedServices, 0, 100_000) || standardHours <= 0 || !validRange(standardHours, 0, 1000)) {
                setError(`Completa la fila ${index + 1} con un tipo de servicio, una cantidad entera entre 0 y 100.000 y un tiempo estándar mayor que 0 y de hasta 1.000 horas.`);
                return;
            }
            demandLines.push({ serviceType, expectedServices, standardHours });
        }
        if (demandLines.length === 0) {
            setError('Registra al menos un servicio. Usa la cantidad 0 para una demanda prevista de cero.');
            return;
        }

        const request = { branchId: Number(branchId), start, end, utilizationTargetPercent, baysPerTechnician, demand: demandLines };
        setCalculating(true);
        setExportError('');
        try {
            const { data } = await api.post<CapacityReport>(endpoint, request);
            setOrderPage(0);
            setResult({ request, report: data });
        } catch (cause) {
            setError(reportError(cause, 'No se pudo calcular la capacidad.'));
        } finally {
            setCalculating(false);
        }
    };

    const exportReport = async () => {
        if (!result) return;
        setExportError('');
        setExporting(true);
        try {
            const { data } = await api.post<Blob>(endpoint, { ...result.request, export: true }, { responseType: 'blob' });
            const signature = new Uint8Array(await data.slice(0, 4).arrayBuffer());
            if (data.type.split(';')[0] !== excelContentType || signature[0] !== 0x50 ||
                signature[1] !== 0x4b || signature[2] !== 0x03 || signature[3] !== 0x04) {
                setExportError('El servidor no devolvió un archivo Excel válido.');
                return;
            }
            const from = result.report.start.replace(/-/g, '');
            const to = result.report.end.replace(/-/g, '');
            downloadReport(data, `capacidad-taller-${from}-${to}.xlsx`);
        } catch (cause) {
            setExportError(reportError(cause, 'No se pudo descargar el informe en Excel.'));
        } finally {
            setExporting(false);
        }
    };

    const report = result?.report;
    const orderOffset = orderPage * ordersPerPage;
    const cards = report && [
        { name: 'Demanda prevista', value: hours(report.demandHours) },
        { name: 'Técnicos necesarios', value: metric(report.techniciansNeeded), detail: equivalent(report.techniciansEquivalent) },
        { name: 'Bahías necesarias', value: metric(report.baysNeeded), detail: equivalent(report.baysEquivalent) },
        { name: 'Concentración en un técnico', value: metric(report.concentrationPercent, ' %'),
            detail: report.topTechnicianName ? `${report.topTechnicianName} · ${integer(report.topTechnicianOrders)} de ${integer(report.orderCount)} OT` : `${integer(report.orderCount)} OT recibidas` },
    ];
    const availabilityMetrics = report && [
        ['Técnicos programados', metric(report.scheduledTechnicians)],
        ['Horas programadas', hours(report.scheduledHours)],
        ['Horas disponibles', hours(report.availableHours)],
        ['Disponibles por técnico', hours(report.averageAvailableHours)],
        ['Efectivas por técnico', hours(report.effectiveHoursPerTechnician)],
    ];

    return (
        <>
            <form onSubmit={calculate} className={`${panel} space-y-4`}>
                <fieldset disabled={calculating || !options} className="space-y-4">
                    <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-5">
                        <label className={label}>Punto de servicio
                            <select id="capacity-point" className={control} value={branchId} onChange={event => setBranchId(event.target.value)} required>
                                <option value="">Seleccionar punto</option>
                                {options?.points.map(point => <option value={point.id} key={point.id}>{point.name}</option>)}
                            </select>
                        </label>
                        <label className={label}>Desde
                            <input id="capacity-start" className={control} type="date" value={start} onChange={event => setStart(event.target.value)} required />
                        </label>
                        <label className={label}>Hasta
                            <input id="capacity-end" className={control} type="date" value={end} onChange={event => setEnd(event.target.value)} required />
                        </label>
                        <label className={label}>Utilización objetivo (%)
                            <input id="capacity-utilization" className={control} type="number" step="any" min="0.01" max="100" value={utilization}
                                placeholder={options && String(options.utilizationTargetPercent) || undefined} onChange={event => setUtilization(event.target.value)} />
                        </label>
                        <label className={label}>Bahías por técnico
                            <input id="capacity-bays" className={control} type="number" step="any" min="0.01" max="100" value={bays}
                                placeholder={options && String(options.baysPerTechnician) || undefined} onChange={event => setBays(event.target.value)} />
                        </label>
                    </div>

                    <div className="space-y-3 rounded-lg border border-slate-200 p-3">
                        <div className="flex flex-wrap items-start justify-between gap-2">
                            <div>
                                <h3 className="font-bold text-slate-800">Demanda prevista</h3>
                                <p className="text-sm text-slate-600">Indica la cantidad esperada y las horas estándar por servicio. El escenario es temporal.</p>
                            </div>
                            <button type="button" disabled={demand.length >= maxDemandLines} onClick={() => {
                                const id = nextDemandId.current++;
                                setDemand(lines => [...lines, blankLine(id)]);
                            }} className={secondaryButton}><Plus size={16} aria-hidden="true" /> Agregar servicio</button>
                        </div>
                        <datalist id="capacity-service-types">
                            {orderTypeOptions.map(([type, name]) => <option key={type} value={name} />)}
                            <option value="Alistamiento" />
                        </datalist>
                        {demand.map((line, index) => <div key={line.id} className="grid items-end gap-2 border-t border-slate-200 pt-2 sm:grid-cols-[minmax(0,2fr)_1fr_1fr_auto]">
                            <label className={label}>Tipo de servicio
                                <input className={control} list="capacity-service-types" maxLength={100} data-field="service" value={line.serviceType}
                                    onChange={event => updateLine(line.id, { serviceType: event.target.value })} />
                            </label>
                            <label className={label}>Servicios esperados
                                <input className={control} type="number" min="0" max="100000" step="1" data-field="expected" value={line.expectedServices}
                                    onChange={event => updateLine(line.id, { expectedServices: event.target.value })} />
                            </label>
                            <label className={label}>Horas por servicio
                                <input className={control} type="number" min="0" max="1000" step="any" data-field="hours" value={line.standardHours}
                                    onChange={event => updateLine(line.id, { standardHours: event.target.value })} />
                            </label>
                            <button type="button" aria-label={`Quitar servicio ${index + 1}`} title="Quitar servicio" disabled={demand.length < 2}
                                className="justify-self-end rounded-lg p-2.5 text-red-700 hover:bg-red-50 disabled:opacity-40"
                                onClick={() => setDemand(lines => lines.filter(item => item.id !== line.id))}><Trash size={18} /></button>
                        </div>)}
                    </div>
                </fieldset>
                <div className="flex flex-wrap items-center gap-3">
                    <button type="submit" disabled={calculating || exporting || !branchId} className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
                        {calculating ? 'Calculando…' : 'Calcular capacidad'}
                    </button>
                    {!options && !optionsError && <p role="status" className="text-sm text-slate-600">Cargando puntos y parámetros…</p>}
                    {options?.points.length === 0 && <p className="text-sm text-slate-600">No tienes puntos disponibles para consultar.</p>}
                </div>
                {optionsError && <div role="alert" className="flex flex-wrap items-center gap-3 text-sm text-red-700">
                    {optionsError}<button type="button" className="font-semibold underline" onClick={() => setOptionsAttempt(value => value + 1)}>Volver a intentar</button>
                </div>}
                {error && <p role="alert" className="text-sm text-red-700">{error}</p>}
            </form>

            {report && cards && availabilityMetrics && <>
                <section aria-labelledby="capacity-summary" className={`${panel} space-y-4`}>
                    <div className="flex flex-wrap items-start justify-between gap-2">
                        <div>
                            <h3 id="capacity-summary" className="text-lg font-bold text-slate-800">Capacidad del taller</h3>
                            <p className="text-sm text-slate-600">{report.branchName} · {date(report.start)} – {date(report.end)}</p>
                            <p className="text-sm text-slate-600">Utilización objetivo {metric(report.utilizationTargetPercent, ' %')} · {metric(report.baysPerTechnician)} bahías por técnico</p>
                        </div>
                        <button type="button" onClick={() => void exportReport()} disabled={calculating || exporting} className={secondaryButton}>
                            <Download size={16} aria-hidden="true" /> {exporting ? 'Descargando…' : 'Descargar Excel'}
                        </button>
                    </div>
                    {exportError && <p role="alert" className="text-sm text-red-700">{exportError}</p>}

                    <dl className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
                        {cards.map(card => <div key={card.name} className="rounded-lg border border-slate-200 bg-slate-50 p-3">
                            <dt className="text-sm font-semibold text-slate-700">{card.name}</dt>
                            <dd className="text-2xl font-bold tabular-nums text-slate-900">{card.value}</dd>
                            {card.detail && <dd className="text-sm text-slate-600">{card.detail}</dd>}
                        </div>)}
                    </dl>

                    <dl className="grid grid-cols-2 gap-3 rounded-lg border border-slate-200 p-3 xl:grid-cols-5">
                        {availabilityMetrics.map(([name, value]) => <div key={name}>
                            <dt className="text-sm text-slate-600">{name}</dt>
                            <dd className="font-semibold tabular-nums text-slate-900">{value}</dd>
                        </div>)}
                    </dl>
                    {report.techniciansNeeded === null && <p className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-900">
                        Sin horas disponibles en el período para calcular los técnicos y las bahías necesarias. Revisa los turnos y las ausencias del punto.
                    </p>}
                    <div className="space-y-1 text-sm text-slate-600">
                        <p>Los técnicos y las bahías necesarios se redondean al entero superior a partir de sus equivalentes exactos.</p>
                        <p>La concentración usa el técnico de cabecera de las OT ingresadas en el período y excluye las anuladas.</p>
                    </div>
                </section>

                <section aria-labelledby="capacity-detail" className={`${panel} space-y-4`}>
                    <h3 id="capacity-detail" className="text-lg font-bold text-slate-800">Detalle de la simulación</h3>
                    <div className="grid gap-4 xl:grid-cols-2">
                        <div className="min-w-0 space-y-2">
                            <h4 className="font-semibold text-slate-800">Demanda aplicada</h4>
                            {report.demand.length === 0 ? <p className="text-sm text-slate-600">Sin servicios en el escenario.</p> : <div className="overflow-auto rounded-lg border border-slate-200">
                                <table className="w-full min-w-[28rem] text-sm">
                                    <thead className="bg-slate-50 text-slate-600"><tr>
                                        <th scope="col" className="px-3 py-2 text-left">Servicio</th><th scope="col" className="px-3 py-2 text-right">Cantidad</th>
                                        <th scope="col" className="px-3 py-2 text-right">Horas unitarias</th><th scope="col" className="px-3 py-2 text-right">Horas previstas</th>
                                    </tr></thead>
                                    <tbody className="divide-y divide-slate-200">{report.demand.map((line, index) => <tr key={`${index}-${line.serviceType}`}>
                                        <th scope="row" className="px-3 py-2 text-left font-medium">{line.serviceType}</th>
                                        <td className="px-3 py-2 text-right">{integer(line.expectedServices)}</td>
                                        <td className="whitespace-nowrap px-3 py-2 text-right">{hours(line.standardHours)}</td>
                                        <td className="whitespace-nowrap px-3 py-2 text-right">{hours(line.expectedHours)}</td>
                                    </tr>)}</tbody>
                                </table>
                            </div>}
                        </div>
                        <div className="min-w-0 space-y-2">
                            <h4 className="font-semibold text-slate-800">Disponibilidad por técnico</h4>
                            {report.availability.length === 0 ? <p className="text-sm text-slate-600">Sin turnos para el período.</p> : <div className="overflow-auto rounded-lg border border-slate-200">
                                <table className="w-full min-w-[19rem] text-sm">
                                    <thead className="bg-slate-50 text-slate-600"><tr>
                                        <th scope="col" className="px-3 py-2 text-left">Técnico</th>
                                        <th scope="col" className="px-3 py-2 text-right">Programadas</th><th scope="col" className="px-3 py-2 text-right">Disponibles</th>
                                    </tr></thead>
                                    <tbody className="divide-y divide-slate-200">{report.availability.map(row => <tr key={row.technicianId}>
                                        <th scope="row" className="px-3 py-2 text-left font-medium">{row.technicianName}</th>
                                        <td className="whitespace-nowrap px-3 py-2 text-right">{hours(row.scheduledHours)}</td>
                                        <td className="whitespace-nowrap px-3 py-2 text-right">{hours(row.availableHours)}</td>
                                    </tr>)}</tbody>
                                </table>
                            </div>}
                        </div>
                    </div>

                    <div className="space-y-2">
                        <h4 className="font-semibold text-slate-800">OT recibidas para la concentración</h4>
                        {report.orders.length === 0 ? <p className="text-sm text-slate-600">Sin OT recibidas en el período.</p> : <div role="region" aria-label="Órdenes para la concentración" tabIndex={0}
                            className="overflow-x-auto rounded-lg border border-slate-200">
                            <table className="w-full min-w-[36rem] text-sm">
                                <thead className="bg-slate-50 text-slate-600"><tr>
                                    <th scope="col" className="px-3 py-2 text-left">OT</th><th scope="col" className="px-3 py-2 text-left">Ingreso</th>
                                    <th scope="col" className="px-3 py-2 text-left">Vehículo</th><th scope="col" className="px-3 py-2 text-left">Tipo de orden</th>
                                    <th scope="col" className="px-3 py-2 text-left">Técnico de cabecera</th>
                                </tr></thead>
                                <tbody className="divide-y divide-slate-200">{report.orders.slice(orderOffset, orderOffset + ordersPerPage).map(order => <tr key={order.id}>
                                    <th scope="row" className="px-3 py-2 text-left font-medium">{order.orderNumber}</th>
                                    <td className="whitespace-nowrap px-3 py-2">{intakeDate(order.intakeDateTime)}</td>
                                    <td className="px-3 py-2">{[order.brand, order.model].filter(Boolean).join(' · ') || '—'}</td>
                                    <td className="px-3 py-2">{orderTypeLabel(order.orderType || 'SIN_TIPO')}</td>
                                    <td className="px-3 py-2">{order.technicianName || 'Sin técnico identificado'}</td>
                                </tr>)}</tbody>
                            </table>
                        </div>}
                        {report.orders.length > ordersPerPage && <nav aria-label="Páginas de órdenes para la concentración" className="flex flex-wrap items-center justify-between gap-2">
                            <p aria-live="polite" className="text-sm text-slate-600">Filas {orderOffset + 1}–{Math.min(orderOffset + ordersPerPage, report.orders.length)} de {report.orders.length}</p>
                            <div className="flex gap-2">
                                <button type="button" className={secondaryButton} disabled={orderPage === 0} onClick={() => setOrderPage(orderPage - 1)}>Anterior</button>
                                <button type="button" className={secondaryButton} disabled={orderOffset + ordersPerPage >= report.orders.length} onClick={() => setOrderPage(orderPage + 1)}>Siguiente</button>
                            </div>
                        </nav>}
                    </div>
                </section>
            </>}
        </>
    );
};

export default WorkshopCapacityReport;
