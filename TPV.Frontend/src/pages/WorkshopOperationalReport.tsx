import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { isAxiosError } from 'axios';
import { Download } from 'lucide-react';
import api from '../api/axios';
import { useAuth } from '../context/AuthContext';

interface WorkshopOrder {
    id: number;
    orderNumber: string;
    branch: string | null;
    brand: string;
    model: string;
    technician: string;
    orderType: string;
    intakeAt: string;
    promisedAt: string | null;
    deliveryAt: string | null;
    statusAtCutoff: string;
    ageAtCutoffDays: number | null;
    isOverdueAtCutoff: boolean;
    stayHours: number | null;
    incompleteDates: boolean;
}

interface WorkshopReport {
    start: string;
    end: string;
    cutoff: string;
    intakes: number;
    openAtCutoff: number;
    overdueAtCutoff: number;
    delivered: number;
    deliveredWithoutPromise: number;
    onTimePercent: number | null;
    averageStayHours: number | null;
    medianStayHours: number | null;
    ordersWithIncompleteDates: number;
    ticketAvailabilityNote: string;
    dailyIntakes: { day: string; orderType: string; count: number }[];
    aging: { minimumDays: number; maximumDays: number | null; count: number }[];
    orders: WorkshopOrder[];
}

const orderTypes = [
    ['GARANTIA', 'Garantía'],
    ['REVISION_GARANTIA', 'Revisión de garantía'],
    ['MANTENIMIENTO_PROGRAMADO', 'Mantenimiento programado'],
    ['REPARACION', 'Reparación'],
    ['RETORNO', 'Retorno'],
    ['OTRO', 'Otro'],
];
const orderTypeLabel = (value: string) => orderTypes.find(([type]) => type === value)?.[1] ?? value;
const cutoffLabels: Record<string, string> = {
    SIN_INGRESO: 'Sin ingreso al corte',
    ABIERTA: 'Abierta',
    ENTREGADA: 'Entregada',
    ANULADA: 'Anulada',
    FECHA_INCOMPLETA: 'Fecha incompleta',
};
const dateFormatter = new Intl.DateTimeFormat('es-CO', { dateStyle: 'short', timeZone: 'UTC' });
const dateTimeFormatter = new Intl.DateTimeFormat('es-CO', { dateStyle: 'short', timeStyle: 'short', timeZone: 'UTC' });
const numberFormatter = new Intl.NumberFormat('es-CO', { maximumFractionDigits: 2 });
const date = (value: string) => dateFormatter.format(new Date(value + 'T00:00:00Z'));
const dateTime = (value: string | null) =>
    value ? dateTimeFormatter.format(new Date(value.slice(0, 19) + 'Z')) : '—';
const metric = (value: number | null, suffix = '') =>
    value === null ? '—' : numberFormatter.format(value) + suffix;
const inputClass = 'w-full rounded-lg border border-gray-300 bg-white px-3 py-2 text-sm text-slate-800';

const WorkshopOperationalReport = () => {
    const { user } = useAuth();
    const isAdmin = user?.roles?.includes('Admin') ?? false;
    const todayParts = new Intl.DateTimeFormat('es-CO', {
        year: 'numeric', month: '2-digit', day: '2-digit', timeZone: 'America/Bogota',
    }).formatToParts(new Date());
    const today = ['year', 'month', 'day'].map(type => todayParts.find(part => part.type === type)?.value).join('-');
    const [start, setStart] = useState(today.slice(0, 7) + '-01');
    const [end, setEnd] = useState(today);
    const [cutoff, setCutoff] = useState(today);
    const [branchId, setBranchId] = useState('');
    const [brand, setBrand] = useState('');
    const [model, setModel] = useState('');
    const [technician, setTechnician] = useState('');
    const [orderType, setOrderType] = useState('');
    const [branches, setBranches] = useState<{ id: number; name: string }[]>([]);
    const [result, setResult] = useState<{ report: WorkshopReport; parameters: URLSearchParams } | null>(null);
    const [loading, setLoading] = useState(false);
    const [exporting, setExporting] = useState(false);
    const [error, setError] = useState('');
    const report = result?.report;

    useEffect(() => {
        if (!isAdmin) return;
        const controller = new AbortController();
        void api.get<{ id: number; name: string }[]>('/branches', { signal: controller.signal })
            .then(response => setBranches(response.data))
            .catch(() => { if (!controller.signal.aborted) setBranches([]); });
        return () => controller.abort();
    }, [isAdmin]);

    const generate = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setError('');
        setResult(null);
        setLoading(true);
        try {
            const parameters = new URLSearchParams({ start, end, cutoff });
            if (isAdmin && branchId) parameters.set('branchId', branchId);
            if (brand.trim()) parameters.set('brand', brand.trim());
            if (model.trim()) parameters.set('model', model.trim());
            if (technician.trim()) parameters.set('technician', technician.trim());
            if (orderType) parameters.set('orderType', orderType);
            const response = await api.get<WorkshopReport>('/reports/workshop-operational', {
                params: parameters,
            });
            setResult({ report: response.data, parameters });
        } catch (cause) {
            if (isAxiosError<{ message?: string }>(cause)) {
                setError(cause.response?.status === 403
                    ? 'Tu usuario no tiene acceso al informe o al punto seleccionado.'
                    : cause.response?.data?.message || 'No se pudo generar el informe.');
            } else {
                setError('No se pudo generar el informe.');
            }
        } finally {
            setLoading(false);
        }
    };

    const exportReport = async () => {
        if (!result) return;
        setError('');
        setExporting(true);
        try {
            const parameters = new URLSearchParams(result.parameters);
            parameters.set('export', 'true');
            const response = await api.get<Blob>('/reports/workshop-operational', {
                params: parameters,
                responseType: 'blob',
            });
            const url = URL.createObjectURL(response.data);
            const link = document.createElement('a');
            link.href = url;
            link.download = `taller-operativo-${result.report.start}-${result.report.end}.xlsx`;
            document.body.appendChild(link);
            link.click();
            link.remove();
            window.setTimeout(() => URL.revokeObjectURL(url), 1000);
        } catch {
            setError('No se pudo descargar el informe en Excel.');
        } finally {
            setExporting(false);
        }
    };

    const metrics = report && [
        ['Entradas', metric(report.intakes)],
        ['Abiertas al corte', metric(report.openAtCutoff)],
        ['Vencidas al corte', metric(report.overdueAtCutoff)],
        ['Entregadas', metric(report.delivered)],
        ['Entregas a tiempo', metric(report.onTimePercent, '%')],
        ['Estadía promedio', metric(report.averageStayHours, ' h')],
        ['Estadía mediana', metric(report.medianStayHours, ' h')],
    ];

    return (
        <>
            <form onSubmit={generate} className="rounded-lg border border-gray-100 bg-white p-4 shadow-md">
                <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
                    <label className="space-y-1 text-sm font-medium text-slate-700">Desde
                        <input className={inputClass} type="date" required value={start} onChange={event => setStart(event.target.value)} />
                    </label>
                    <label className="space-y-1 text-sm font-medium text-slate-700">Hasta
                        <input className={inputClass} type="date" min={start} required value={end} onChange={event => setEnd(event.target.value)} />
                    </label>
                    <label className="space-y-1 text-sm font-medium text-slate-700">Fecha de corte
                        <input className={inputClass} type="date" required value={cutoff} onChange={event => setCutoff(event.target.value)} />
                    </label>
                    {isAdmin && <label className="space-y-1 text-sm font-medium text-slate-700">Punto
                        <select className={inputClass} value={branchId} onChange={event => setBranchId(event.target.value)}>
                            <option value="">Todos los puntos</option>
                            {branches.map(branch => <option key={branch.id} value={branch.id}>{branch.name}</option>)}
                        </select>
                    </label>}
                    <label className="space-y-1 text-sm font-medium text-slate-700">Marca
                        <input className={inputClass} value={brand} onChange={event => setBrand(event.target.value)} />
                    </label>
                    <label className="space-y-1 text-sm font-medium text-slate-700">Modelo
                        <input className={inputClass} value={model} onChange={event => setModel(event.target.value)} />
                    </label>
                    <label className="space-y-1 text-sm font-medium text-slate-700">Técnico
                        <input className={inputClass} value={technician} onChange={event => setTechnician(event.target.value)} />
                    </label>
                    <label className="space-y-1 text-sm font-medium text-slate-700">Tipo de orden
                        <select className={inputClass} value={orderType} onChange={event => setOrderType(event.target.value)}>
                            <option value="">Todos los tipos</option>
                            {orderTypes.map(([type, label]) => <option key={type} value={type}>{label}</option>)}
                        </select>
                    </label>
                </div>
                <button type="submit" disabled={loading} className="mt-4 rounded-lg bg-blue-600 px-4 py-2 text-sm font-bold text-white hover:bg-blue-700 disabled:bg-blue-300">
                    {loading ? 'Generando...' : 'Generar informe'}
                </button>
                {error && <p className="mt-3 text-sm text-red-700" role="alert">{error}</p>}
            </form>

            {report && metrics && <section className="space-y-5 rounded-lg border border-gray-100 bg-white p-4 shadow-md">
                <div className="flex flex-wrap items-start justify-between gap-3">
                    <div>
                        <h3 className="text-lg font-semibold text-slate-800">Taller operativo</h3>
                        <p className="text-sm text-slate-600">{date(report.start)} – {date(report.end)} · Corte al {date(report.cutoff)} · Hora de Colombia</p>
                    </div>
                    <button type="button" onClick={exportReport} disabled={exporting}
                        className="inline-flex items-center gap-2 rounded-lg border border-slate-300 px-3 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-60">
                        <Download size={16} /> {exporting ? 'Descargando...' : 'Descargar Excel'}
                    </button>
                </div>
                <dl className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
                    {metrics.map(([label, value]) => <div key={label} className="rounded-lg border border-slate-100 bg-slate-50 p-3">
                        <dt className="text-sm text-slate-600">{label}</dt>
                        <dd className="text-xl font-semibold tabular-nums text-slate-900">{value}</dd>
                    </div>)}
                </dl>
                {report.deliveredWithoutPromise > 0 && <p className="text-sm text-slate-600">
                    Entregas sin promesa registrada incluidas en el total de entregas: {report.deliveredWithoutPromise}.
                </p>}
                {report.ordersWithIncompleteDates > 0 && <p className="text-sm text-amber-800">
                    Órdenes con fechas incompletas o inconsistentes: {report.ordersWithIncompleteDates}. Revise el detalle.
                </p>}
                <p className="text-sm text-slate-600">{report.ticketAvailabilityNote}</p>

                <div className="grid items-start gap-4 lg:grid-cols-2">
                    <section className="rounded-lg border border-slate-200 p-3">
                        <h4 className="font-semibold text-slate-800">Antigüedad de las órdenes abiertas</h4>
                        <dl className="mt-2 grid grid-cols-2 gap-2 text-sm sm:grid-cols-4">
                            {report.aging.map(bucket => <div key={bucket.minimumDays} className="rounded bg-slate-50 p-2">
                                <dt>{bucket.maximumDays === null ? `${bucket.minimumDays} o más` : `${bucket.minimumDays}–${bucket.maximumDays}`} días</dt>
                                <dd className="font-semibold">{bucket.count}</dd>
                            </div>)}
                        </dl>
                    </section>
                    <details className="rounded-lg border border-slate-200 p-3">
                        <summary className="cursor-pointer font-semibold text-slate-800">Entradas por día y tipo</summary>
                        {report.dailyIntakes.length === 0 ? <p className="mt-3 text-sm text-slate-600">Sin entradas en el periodo.</p> :
                            <table className="mt-3 w-full text-left text-sm">
                                <thead><tr><th>Día</th><th>Tipo</th><th className="text-right">Entradas</th></tr></thead>
                                <tbody>{report.dailyIntakes.map(row => <tr key={row.day + row.orderType} className="border-t border-slate-100">
                                    <td className="py-2">{date(row.day)}</td><td>{orderTypeLabel(row.orderType)}</td><td className="text-right">{row.count}</td>
                                </tr>)}</tbody>
                            </table>}
                    </details>
                </div>

                <h4 className="font-semibold text-slate-800">Detalle de órdenes</h4>
                {report.orders.length === 0 ? <p className="text-sm text-slate-600">Sin órdenes para los filtros seleccionados.</p> :
                    <div className="overflow-x-auto">
                        <table className="w-full whitespace-nowrap text-left text-sm text-slate-700">
                            <thead className="bg-slate-100 text-xs text-slate-600">
                                <tr>{['Orden', 'Punto', 'Vehículo', 'Técnico', 'Tipo', 'Ingreso', 'Promesa', 'Entrega', 'Estado al corte', 'Días abierta', 'Estadía'].map(header =>
                                    <th key={header} scope="col" className="px-3 py-2">{header}</th>)}</tr>
                            </thead>
                            <tbody>{report.orders.map(order => <tr key={order.id} className="border-b border-slate-100">
                                <td className="px-3 py-2 font-semibold">{order.orderNumber}
                                    {order.incompleteDates && <span className="block text-xs text-amber-800">Revisar fechas</span>}
                                </td>
                                <td className="px-3 py-2">{order.branch || '—'}</td>
                                <td className="px-3 py-2">{order.brand} {order.model}</td>
                                <td className="px-3 py-2">{order.technician || '—'}</td>
                                <td className="px-3 py-2">{orderTypeLabel(order.orderType)}</td>
                                <td className="px-3 py-2">{dateTime(order.intakeAt)}</td>
                                <td className="px-3 py-2">{dateTime(order.promisedAt)}</td>
                                <td className="px-3 py-2">{dateTime(order.deliveryAt)}</td>
                                <td className={`px-3 py-2 ${order.isOverdueAtCutoff ? 'font-semibold text-amber-800' : ''}`}>
                                    {order.isOverdueAtCutoff ? 'Vencida' : cutoffLabels[order.statusAtCutoff]}
                                </td>
                                <td className="px-3 py-2">{metric(order.ageAtCutoffDays)}</td>
                                <td className="px-3 py-2">{metric(order.stayHours, ' h')}</td>
                            </tr>)}</tbody>
                        </table>
                    </div>}
            </section>}
        </>
    );
};

export default WorkshopOperationalReport;
