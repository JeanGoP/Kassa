import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { isAxiosError } from 'axios';
import { Download } from 'lucide-react';
import api from '../api/axios';
import { useAuth } from '../context/AuthContext';
import { downloadReport, orderTypeLabel } from '../utils/workshopReports';

interface FilterOption { id: number; name: string }

interface PerformanceOptions {
    points: FilterOption[];
    technicians: FilterOption[];
    brands: string[];
    models: { brand: string; model: string }[];
    orderTypes: string[];
    utilizationMinimumPercent: number;
    utilizationMaximumPercent: number;
}

interface Metrics {
    scheduledHours: number;
    availableHours: number;
    workedHours: number;
    billedHours: number;
    utilizationPercent: number | null;
    efficiencyPercent: number | null;
    productivityPercent: number | null;
    completedWithoutStandard: number;
    manualWorkedHours: number;
}

interface PerformanceRow extends Metrics {
    branchId: number;
    branchName: string;
    technicianId: number;
    technicianName: string;
    brand: string | null;
}

interface PerformanceOrder {
    orderId: number;
    orderNumber: string;
    branchId: number;
    branchName: string;
    technicianId: number | null;
    technicianName: string;
    brand: string;
    model: string;
    orderType: string;
    workedHours: number;
    billedHours: number;
    manualWorkedHours: number;
    completedWithoutStandard: number;
    completedWithoutDate: number;
    completedWithoutTechnician: number;
}

interface PerformanceReport {
    start: string;
    end: string;
    branchId: number | null;
    branchName?: string | null;
    technicianId: number | null;
    technicianName?: string | null;
    brand: string | null;
    model: string | null;
    orderType: string | null;
    utilizationMinimumPercent: number;
    utilizationMaximumPercent: number;
    completedWithoutDate?: number;
    completedWithoutTechnician?: number;
    totals: Metrics;
    rows: PerformanceRow[];
    orders: PerformanceOrder[];
}

const endpoint = '/reports/technician-performance';
const excelContentType = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';
const periodLimit = 93;
const dayMilliseconds = 86_400_000;
const ordersPerPage = 15;
const control = 'w-full min-w-0 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-800 focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:bg-slate-50';
const panel = 'rounded-xl border border-slate-200 bg-white p-4 shadow-sm';
const secondaryButton = 'inline-flex items-center justify-center gap-2 rounded-lg border border-slate-300 px-3 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50';
const numberFormat = new Intl.NumberFormat('es-CO', { maximumFractionDigits: 2 });
const dateFormat = new Intl.DateTimeFormat('es-CO', { dateStyle: 'short', timeZone: 'UTC' });
const colombiaCalendar = new Intl.DateTimeFormat('es-CO', {
    year: 'numeric', month: '2-digit', day: '2-digit', timeZone: 'America/Bogota',
});

const hours = (value: number) => `${numberFormat.format(value)} h`;
const percent = (value: number | null) => value === null ? 'Sin base' : `${numberFormat.format(value)} %`;
const completedLabel = (count: number) => count === 1 ? 'trabajo terminado' : 'trabajos terminados';
const calendarTime = (value: string) => Date.parse(`${value}T00:00:00Z`);
const formatDate = (value: string) => dateFormat.format(calendarTime(value));
const localToday = () => {
    const parts = colombiaCalendar.formatToParts(new Date());
    return ['year', 'month', 'day'].map(type => parts.find(part => part.type === type)?.value).join('-');
};

function reportError(error: unknown, fallback: string) {
    if (!isAxiosError<{ message?: string }>(error)) return fallback;
    if (error.response?.status === 403) return 'Tu usuario no tiene acceso al informe o al punto seleccionado.';
    return error.response?.data?.message || fallback;
}

function utilizationStatus(value: number | null, minimum: number, maximum: number) {
    if (value === null) return { label: '', color: 'text-slate-500' };
    if (value < minimum) return { label: 'Por debajo del objetivo', color: 'text-amber-800' };
    if (value > maximum) return { label: 'Por encima del objetivo', color: 'text-sky-800' };
    return { label: 'En el objetivo', color: 'text-emerald-800' };
}

const TechnicianPerformanceReport = () => {
    const { user } = useAuth();
    const isAdmin = user?.roles?.includes('Admin') ?? false;
    const [start, setStart] = useState(() => `${localToday().slice(0, 7)}-01`);
    const [end, setEnd] = useState(localToday);
    const [branchId, setBranchId] = useState('');
    const [technicianId, setTechnicianId] = useState('');
    const [brand, setBrand] = useState('');
    const [model, setModel] = useState('');
    const [orderType, setOrderType] = useState('');
    const [options, setOptions] = useState<PerformanceOptions | null>(null);
    const [loadingOptions, setLoadingOptions] = useState(true);
    const [optionsError, setOptionsError] = useState('');
    const [optionsAttempt, setOptionsAttempt] = useState(0);
    const [result, setResult] = useState<{ report: PerformanceReport; scope: string; parameters: URLSearchParams } | null>(null);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState('');
    const [exporting, setExporting] = useState(false);
    const [exportError, setExportError] = useState('');
    const [orderPage, setOrderPage] = useState(0);

    const scopedBranchId = isAdmin ? branchId : '';
    useEffect(() => {
        const controller = new AbortController();
        setLoadingOptions(true);
        setOptionsError('');
        const params = scopedBranchId ? { branchId: scopedBranchId } : undefined;
        void api.get<PerformanceOptions>(`${endpoint}/options`, { params, signal: controller.signal })
            .then(({ data }) => setOptions(data))
            .catch(cause => {
                if (!controller.signal.aborted) setOptionsError(reportError(cause, 'No se pudieron cargar los filtros.'));
            })
            .finally(() => { if (!controller.signal.aborted) setLoadingOptions(false); });
        return () => controller.abort();
    }, [scopedBranchId, optionsAttempt]);

    const selectBranch = (value: string) => {
        setLoadingOptions(true);
        setBranchId(value);
        setTechnicianId('');
        setBrand('');
        setModel('');
        setOrderType('');
    };

    const generate = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setError('');
        const days = (calendarTime(end) - calendarTime(start)) / dayMilliseconds + 1;
        if (!Number.isFinite(days) || days < 1 || days > periodLimit) {
            setError(`Selecciona un período de hasta ${periodLimit} días, con la fecha final igual o posterior a la inicial.`);
            return;
        }

        setExportError('');
        setLoading(true);
        try {
            const params = new URLSearchParams({ start, end });
            if (scopedBranchId) params.set('branchId', scopedBranchId);
            if (technicianId) params.set('technicianId', technicianId);
            if (brand) params.set('brand', brand);
            if (model) params.set('model', model);
            if (orderType) params.set('orderType', orderType);
            const { data } = await api.get<PerformanceReport>(endpoint, { params });
            const pointName = data.branchName ?? options?.points.find(point => point.id === data.branchId)?.name;
            const technicianName = data.technicianName ?? options?.technicians.find(technician => technician.id === data.technicianId)?.name;
            const scope = [
                pointName || (isAdmin ? 'Puntos accesibles' : 'Puntos asignados'),
                technicianName,
                data.brand,
                data.model,
                data.orderType && orderTypeLabel(data.orderType),
            ].filter(Boolean).join(' · ');
            setOrderPage(0);
            setResult({ report: data, scope, parameters: params });
        } catch (cause) {
            setError(reportError(cause, 'No se pudo generar el informe.'));
        } finally {
            setLoading(false);
        }
    };

    const exportReport = async () => {
        if (!result) return;
        setExportError('');
        setExporting(true);
        try {
            const params = new URLSearchParams(result.parameters);
            params.set('export', 'true');
            const { data } = await api.get<Blob>(endpoint, { params, responseType: 'blob' });
            const signature = new Uint8Array(await data.slice(0, 4).arrayBuffer());
            if (data.type.split(';', 1)[0] !== excelContentType ||
                signature[0] !== 0x50 || signature[1] !== 0x4b || signature[2] !== 0x03 || signature[3] !== 0x04) {
                setExportError('El servidor no devolvió un archivo Excel válido.');
                return;
            }
            const from = result.report.start.replace(/-/g, '');
            const to = result.report.end.replace(/-/g, '');
            downloadReport(data, `indicadores-tecnicos-${from}-${to}.xlsx`);
        } catch (cause) {
            setExportError(reportError(cause, 'No se pudo descargar el informe en Excel.'));
        } finally {
            setExporting(false);
        }
    };

    const filterOptionsDisabled = loadingOptions || Boolean(optionsError);
    const models = Array.from(new Set((options?.models ?? [])
        .filter(option => !brand || option.brand === brand)
        .map(option => option.model)));
    const report = result?.report;
    const orders = report?.orders ?? [];
    const orderOffset = orderPage * ordersPerPage;
    const totals = report?.totals;
    const utilization = report && utilizationStatus(report.totals.utilizationPercent, report.utilizationMinimumPercent, report.utilizationMaximumPercent);
    const minimum = report?.utilizationMinimumPercent ?? options?.utilizationMinimumPercent;
    const maximum = report?.utilizationMaximumPercent ?? options?.utilizationMaximumPercent;
    const target = minimum !== undefined && maximum !== undefined ? `${numberFormat.format(minimum)}–${percent(maximum)}` : null;
    const missingDate = report?.completedWithoutDate ?? 0;
    const missingTechnician = report?.completedWithoutTechnician ?? 0;
    const indicators = totals && [
        { label: 'Utilización', value: totals.utilizationPercent, definition: 'Horas trabajadas ÷ disponibles', color: utilization?.color, status: utilization?.label },
        { label: 'Eficiencia', value: totals.efficiencyPercent, definition: 'Horas facturadas ÷ trabajadas' },
        { label: 'Productividad', value: totals.productivityPercent, definition: 'Horas facturadas ÷ disponibles' },
    ];
    const accumulatedHours = totals && [
        ['Programadas', totals.scheduledHours],
        ['Disponibles', totals.availableHours],
        ['Trabajadas', totals.workedHours],
        ['Facturadas', totals.billedHours],
    ] as const;

    return (
        <>
            <form onSubmit={generate} className={panel}>
                <fieldset disabled={loading} className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
                    <label className="space-y-1 text-sm font-medium text-slate-700">
                        Desde
                        <input id="performance-start" className={control} type="date" required value={start} onChange={event => setStart(event.target.value)} />
                    </label>
                    <label className="space-y-1 text-sm font-medium text-slate-700">
                        Hasta
                        <input id="performance-end" className={control} type="date" required value={end} onChange={event => setEnd(event.target.value)} />
                    </label>
                    {isAdmin && <label className="space-y-1 text-sm font-medium text-slate-700">
                        Punto
                        <select id="performance-point" className={control} value={branchId} disabled={!options} onChange={event => selectBranch(event.target.value)}>
                            <option value="">Todos los puntos</option>
                            {options?.points.map(point => <option key={point.id} value={point.id}>{point.name}</option>)}
                        </select>
                    </label>}
                    <label className="space-y-1 text-sm font-medium text-slate-700">
                        Técnico
                        <select id="performance-technician" className={control} value={technicianId} disabled={filterOptionsDisabled} onChange={event => setTechnicianId(event.target.value)}>
                            <option value="">Todos los técnicos</option>
                            {options?.technicians.map(technician => <option key={technician.id} value={technician.id}>{technician.name}</option>)}
                        </select>
                    </label>
                    <label className="space-y-1 text-sm font-medium text-slate-700">
                        Marca
                        <select id="performance-brand" className={control} value={brand} disabled={filterOptionsDisabled} onChange={event => { setBrand(event.target.value); setModel(''); }}>
                            <option value="">Todas las marcas</option>
                            {options?.brands.map(name => <option key={name} value={name}>{name}</option>)}
                        </select>
                    </label>
                    <label className="space-y-1 text-sm font-medium text-slate-700">
                        Modelo
                        <select id="performance-model" className={control} value={model} disabled={filterOptionsDisabled} onChange={event => setModel(event.target.value)}>
                            <option value="">Todos los modelos</option>
                            {models.map(name => <option key={name} value={name}>{name}</option>)}
                        </select>
                    </label>
                    <label className="space-y-1 text-sm font-medium text-slate-700">
                        Tipo de orden
                        <select id="performance-order-type" className={control} value={orderType} disabled={filterOptionsDisabled} onChange={event => setOrderType(event.target.value)}>
                            <option value="">Todos los tipos</option>
                            {options?.orderTypes?.map(type => <option key={type} value={type}>{orderTypeLabel(type)}</option>)}
                        </select>
                    </label>
                </fieldset>
                <div className="mt-4 flex flex-wrap items-center gap-3">
                    <button type="submit" disabled={loading || exporting || filterOptionsDisabled} className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
                        {loading ? 'Generando…' : 'Generar informe'}
                    </button>
                    {loadingOptions && <p role="status" className="text-sm text-slate-600">Cargando filtros…</p>}
                    {!report && target && <p className="text-sm text-slate-600">Objetivo de utilización {target}</p>}
                </div>
                {optionsError && <div className="mt-3 flex flex-wrap items-center gap-3 text-sm text-red-700" role="alert">
                    {optionsError}
                    <button type="button" className="font-semibold underline" onClick={() => setOptionsAttempt(value => value + 1)}>Volver a intentar</button>
                </div>}
                {error && <p role="alert" className="mt-3 text-sm text-red-700">{error}</p>}
            </form>

            {report && totals && indicators && accumulatedHours && <section aria-labelledby="performance-summary" className={`${panel} space-y-4`}>
                <div className="flex flex-wrap items-start justify-between gap-2">
                    <div>
                        <h3 id="performance-summary" className="text-lg font-bold text-slate-800">Indicadores de técnicos</h3>
                        <p className="text-sm text-slate-600">{formatDate(report.start)} – {formatDate(report.end)} · {result?.scope}</p>
                    </div>
                    <div className="flex flex-wrap items-center gap-3">
                        {target && <p className="text-sm font-semibold text-slate-700">Objetivo de utilización {target}</p>}
                        <button type="button" onClick={() => void exportReport()} disabled={loading || exporting} className={secondaryButton}>
                            <Download size={16} aria-hidden="true" /> {exporting ? 'Descargando…' : 'Descargar Excel'}
                        </button>
                    </div>
                </div>
                {exportError && <p role="alert" className="text-sm text-red-700">{exportError}</p>}

                <dl className="grid gap-3 sm:grid-cols-3">
                    {indicators.map(indicator => <div key={indicator.label} className="rounded-lg border border-slate-200 bg-slate-50 p-3">
                        <dt className="text-sm font-semibold text-slate-700">{indicator.label}</dt>
                        <dd>
                            <span className={`block text-2xl font-bold tabular-nums ${indicator.color ?? (indicator.value === null ? 'text-slate-500' : 'text-slate-900')}`}>
                                {percent(indicator.value)}
                            </span>
                            <span className="block text-sm text-slate-600">{indicator.definition}{indicator.status ? ` · ${indicator.status}` : ''}</span>
                        </dd>
                    </div>)}
                </dl>

                <dl aria-label="Horas del período" className="grid grid-cols-2 gap-3 rounded-lg border border-slate-200 p-3 sm:grid-cols-4">
                    {accumulatedHours.map(([label, value]) => <div key={label}>
                        <dt className="text-sm text-slate-600">Horas {label.toLowerCase()}</dt>
                        <dd className="font-semibold tabular-nums text-slate-900">{hours(value)}</dd>
                    </div>)}
                </dl>

                <div className="space-y-1 text-sm text-slate-600">
                    <p>Las horas facturadas suman el tiempo estándar de los trabajos terminados a cargo del cliente o de la fábrica.</p>
                    {(report.brand || report.model || report.orderType) && <p>Los filtros de marca, modelo y tipo de orden acotan las horas de las OT. Las horas disponibles corresponden a toda la jornada del punto.</p>}
                    {report.rows.length > 0 && <p>«Sin base» indica que faltan horas para calcular la tasa o que hay trabajos terminados sin tiempo estándar.</p>}
                </div>

                {(totals.completedWithoutStandard > 0 || missingDate > 0 || missingTechnician > 0 || totals.manualWorkedHours > 0) && <ul aria-label="Datos del cálculo" className="space-y-1 rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-950">
                    {totals.completedWithoutStandard > 0 && <li>Hay <strong>{totals.completedWithoutStandard}</strong> {completedLabel(totals.completedWithoutStandard)} sin tiempo estándar. Las horas facturadas muestran el subtotal registrado.</li>}
                    {missingDate > 0 && <li>Hay <strong>{missingDate}</strong> {completedLabel(missingDate)} sin fecha de finalización verificable.</li>}
                    {missingTechnician > 0 && <li>Hay <strong>{missingTechnician}</strong> {completedLabel(missingTechnician)} sin técnico identificado.</li>}
                    {totals.manualWorkedHours > 0 && <li>Hay <strong>{hours(totals.manualWorkedHours)}</strong> registradas manualmente. Las tasas usan las horas medidas con el cronómetro.</li>}
                </ul>}

                {report.rows.length === 0 ? <p className="rounded-lg bg-slate-50 p-3 text-sm text-slate-600">Sin datos de técnicos para el período y los filtros seleccionados.</p> : (
                    <div role="region" aria-label="Indicadores por técnico y punto" tabIndex={0} className="overflow-x-auto rounded-lg border border-slate-200">
                        <table className="w-full min-w-[48rem] text-sm">
                            <thead className="bg-slate-50 text-xs text-slate-600">
                                <tr>
                                    <th scope="col" className="px-3 py-2 text-left">Técnico y punto</th>
                                    <th scope="col" className="px-2 py-2 text-right">Programadas</th>
                                    <th scope="col" className="px-2 py-2 text-right">Disponibles</th>
                                    <th scope="col" className="px-2 py-2 text-right">Trabajadas</th>
                                    <th scope="col" className="px-2 py-2 text-right">Facturadas</th>
                                    <th scope="col" className="px-2 py-2 text-right">Utilización</th>
                                    <th scope="col" className="px-2 py-2 text-right">Eficiencia</th>
                                    <th scope="col" className="px-2 py-2 text-right">Productividad</th>
                                    <th scope="col" className="px-3 py-2 text-left">Datos del cálculo</th>
                                </tr>
                            </thead>
                            <tbody className="divide-y divide-slate-200 text-slate-800">
                                {report.rows.map(row => {
                                    const status = utilizationStatus(row.utilizationPercent, report.utilizationMinimumPercent, report.utilizationMaximumPercent);
                                    return <tr key={`${row.branchId}-${row.technicianId}-${row.brand ?? ''}`}>
                                        <th scope="row" className="px-3 py-2 text-left font-medium">
                                            <span className="block">{row.technicianName}</span>
                                            <span className="block text-xs font-normal text-slate-600">{row.branchName}{row.brand ? ` · ${row.brand}` : ''}</span>
                                        </th>
                                        <td className="whitespace-nowrap px-2 py-2 text-right tabular-nums">{hours(row.scheduledHours)}</td>
                                        <td className="whitespace-nowrap px-2 py-2 text-right tabular-nums">{hours(row.availableHours)}</td>
                                        <td className="whitespace-nowrap px-2 py-2 text-right tabular-nums">{hours(row.workedHours)}</td>
                                        <td className="whitespace-nowrap px-2 py-2 text-right tabular-nums">{hours(row.billedHours)}</td>
                                        <td className={`whitespace-nowrap px-2 py-2 text-right font-semibold tabular-nums ${status.color}`} title={status.label || undefined}>{percent(row.utilizationPercent)}</td>
                                        <td className="whitespace-nowrap px-2 py-2 text-right tabular-nums">{percent(row.efficiencyPercent)}</td>
                                        <td className="whitespace-nowrap px-2 py-2 text-right tabular-nums">{percent(row.productivityPercent)}</td>
                                        <td className="px-3 py-2 text-xs text-slate-600">
                                            {row.completedWithoutStandard > 0 && <span className="block">{row.completedWithoutStandard} sin estándar</span>}
                                            {row.manualWorkedHours > 0 && <span className="block">{hours(row.manualWorkedHours)} manuales</span>}
                                            {row.completedWithoutStandard === 0 && row.manualWorkedHours === 0 && '—'}
                                        </td>
                                    </tr>;
                                })}
                            </tbody>
                        </table>
                    </div>
                )}
            </section>}

            {report && <section aria-labelledby="performance-orders" className={`${panel} space-y-3`}>
                <div>
                    <h3 id="performance-orders" className="text-lg font-bold text-slate-800">Detalle por OT y técnico</h3>
                    <p className="text-sm text-slate-600">Una orden puede aparecer en varias filas si participaron varios técnicos.</p>
                </div>
                {orders.length === 0 ? <p className="rounded-lg bg-slate-50 p-3 text-sm text-slate-600">Sin órdenes para el período y los filtros seleccionados.</p> : (
                    <div role="region" aria-label="Horas y datos por orden de taller y técnico" tabIndex={0} className="overflow-x-auto rounded-lg border border-slate-200">
                        <table className="w-full min-w-[48rem] text-sm">
                            <thead className="bg-slate-50 text-xs text-slate-600">
                                <tr>
                                    <th scope="col" className="px-3 py-2 text-left">OT y punto</th>
                                    <th scope="col" className="px-3 py-2 text-left">Técnico</th>
                                    <th scope="col" className="px-3 py-2 text-left">Vehículo</th>
                                    <th scope="col" className="px-3 py-2 text-left">Tipo de orden</th>
                                    <th scope="col" className="px-2 py-2 text-right">Trabajadas</th>
                                    <th scope="col" className="px-2 py-2 text-right">Facturadas</th>
                                    <th scope="col" className="px-2 py-2 text-right">Manuales</th>
                                    <th scope="col" className="px-3 py-2 text-left">Datos del cálculo</th>
                                </tr>
                            </thead>
                            <tbody className="divide-y divide-slate-200 text-slate-800">
                                {orders.slice(orderOffset, orderOffset + ordersPerPage).map(order => {
                                    const warnings = [
                                        order.completedWithoutStandard > 0 && `${order.completedWithoutStandard} sin estándar`,
                                        order.completedWithoutDate > 0 && `${order.completedWithoutDate} sin fecha de finalización`,
                                        order.completedWithoutTechnician > 0 && `${order.completedWithoutTechnician} sin técnico identificado`,
                                    ].filter((value): value is string => Boolean(value));
                                    return <tr key={`${order.branchId}-${order.orderId}-${order.technicianId ?? ''}`}>
                                        <th scope="row" className="whitespace-nowrap px-3 py-2 text-left font-medium">
                                            <span className="block">{order.orderNumber}</span>
                                            <span className="block text-xs font-normal text-slate-600">{order.branchName}</span>
                                        </th>
                                        <td className="px-3 py-2">{order.technicianName || 'Sin técnico identificado'}</td>
                                        <td className="px-3 py-2">{[order.brand, order.model || 'Sin modelo'].filter(Boolean).join(' · ')}</td>
                                        <td className="px-3 py-2">{orderTypeLabel(order.orderType || 'SIN_TIPO')}</td>
                                        <td className="whitespace-nowrap px-2 py-2 text-right tabular-nums">{hours(order.workedHours)}</td>
                                        <td className="whitespace-nowrap px-2 py-2 text-right tabular-nums">{hours(order.billedHours)}</td>
                                        <td className="whitespace-nowrap px-2 py-2 text-right tabular-nums">{hours(order.manualWorkedHours)}</td>
                                        <td className="px-3 py-2 text-xs text-slate-600">
                                            {warnings.length > 0 ? warnings.map(warning => <span key={warning} className="block">{warning}</span>) : '—'}
                                        </td>
                                    </tr>;
                                })}
                            </tbody>
                        </table>
                    </div>
                )}
                {orders.length > ordersPerPage && <nav aria-label="Páginas del detalle por OT" className="flex flex-wrap items-center justify-between gap-2">
                    <p aria-live="polite" className="text-sm text-slate-600">Filas {orderOffset + 1}–{Math.min(orderOffset + ordersPerPage, orders.length)} de {orders.length}</p>
                    <div className="flex gap-2">
                        <button type="button" className={secondaryButton} disabled={orderPage === 0} onClick={() => setOrderPage(orderPage - 1)}>Anterior</button>
                        <button type="button" className={secondaryButton} disabled={orderOffset + ordersPerPage >= orders.length} onClick={() => setOrderPage(orderPage + 1)}>Siguiente</button>
                    </div>
                </nav>}
            </section>}
        </>
    );
};

export default TechnicianPerformanceReport;
