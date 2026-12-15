import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { isAxiosError } from 'axios';
import { Download } from 'lucide-react';
import api from '../api/axios';
import { downloadReport, orderTypeLabel } from '../utils/workshopReports';

interface Option { id: number; name: string }
interface GrossProfitOptions {
    points: Option[];
    brands: Option[];
    models: (Option & { brandId: number })[];
    technicians: Option[];
    orderTypes: string[];
}

interface Totals {
    netMerchandiseSales: number;
    merchandiseCost: number;
    merchandiseProfit: number | null;
    customerLabor: number | null;
    valuedFactoryLabor: number;
    factoryLabor: number | null;
    totalLabor: number | null;
    grossProfit: number | null;
    dataIssues: number;
}

interface Stream {
    code: string;
    label: string;
    netSales: number;
    cost: number;
    profit: number | null;
    marginPercent: number | null;
    issues: number;
}

interface ReportLine {
    source: string;
    date: string;
    branchId: number;
    branchName: string;
    documentId: number;
    documentNumber: string;
    orderId: number | null;
    orderNumber: string | null;
    reference: string;
    classification: string;
    stream: string;
    netAmount: number | null;
    cost: number | null;
    issue: string | null;
}

interface GrossProfitResult {
    start: string;
    end: string;
    points: { branchId: number; branchName: string; totals: Totals; streams: Stream[] }[];
    totals: Totals;
    streams: Stream[];
    lines: ReportLine[];
    lineCount: number;
}

const endpoint = '/reports/gross-profit';
const excelContentType = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';
const maxDays = 93;
const pageSize = 15;
const panel = 'rounded-xl border border-slate-200 bg-white p-4 shadow-sm';
const label = 'block space-y-1 text-sm font-medium text-slate-700';
const control = 'w-full min-w-0 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-800 focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:bg-slate-50';
const secondaryButton = 'inline-flex items-center justify-center gap-2 rounded-lg border border-slate-300 px-3 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50';
const tableRegion = 'overflow-x-auto rounded-lg border border-slate-200';
const valueCell = 'whitespace-nowrap px-3 py-2 text-right tabular-nums';
const pending = 'Pendiente de datos';
const currencyFormat = new Intl.NumberFormat('es-CO', {
    style: 'currency', currency: 'COP', currencyDisplay: 'code', minimumFractionDigits: 0, maximumFractionDigits: 2,
});
const numberFormat = new Intl.NumberFormat('es-CO', { maximumFractionDigits: 2 });
const dateFormat = new Intl.DateTimeFormat('es-CO', { dateStyle: 'short', timeZone: 'UTC' });
const dateTimeFormat = new Intl.DateTimeFormat('es-CO', { dateStyle: 'short', timeStyle: 'short', timeZone: 'UTC' });
const colombiaCalendar = new Intl.DateTimeFormat('es-CO', { year: 'numeric', month: '2-digit', day: '2-digit', timeZone: 'America/Bogota' });

const money = (value: number | null) => value === null ? pending : currencyFormat.format(value);
const margin = (value: number | null, issues: number) => value === null
    ? (issues > 0 ? pending : 'Sin base')
    : `${numberFormat.format(value)} %`;
const recordedAmount = (value: number, hasIssues: boolean, description: string) => <>
    {money(value)}
    {hasIssues && <span className="block text-xs font-normal text-slate-600">{description}</span>}
</>;
const lineCost = (line: ReportLine) => line.cost === null &&
    (line.stream === 'Mano de obra cliente' || line.stream === 'Mano de obra fábrica') ? 'No aplica' : money(line.cost);
const calendarTime = (value: string) => Date.parse(`${value}T00:00:00Z`);
const reportDate = (value: string) => dateFormat.format(calendarTime(value));
const lineDate = (value: string) => dateTimeFormat.format(Date.parse(`${value.slice(0, 19)}Z`));
const localToday = () => {
    const parts = colombiaCalendar.formatToParts(new Date());
    return ['year', 'month', 'day'].map(type => parts.find(part => part.type === type)?.value).join('-');
};

function errorText(error: unknown, fallback: string) {
    if (!isAxiosError<{ message?: string }>(error)) return fallback;
    if (error.response?.status === 403) return 'Tu usuario no tiene acceso al informe o al punto seleccionado.';
    return error.response?.data?.message || fallback;
}

const GrossProfitReport = () => {
    const [filters, setFilters] = useState(() => {
        const end = localToday();
        return { start: `${end.slice(0, 7)}-01`, end, branchId: '', brandId: '', modelId: '', technicianId: '', orderType: '' };
    });
    const [options, setOptions] = useState<GrossProfitOptions | null>(null);
    const [optionsError, setOptionsError] = useState('');
    const [optionsAttempt, setOptionsAttempt] = useState(0);
    const [result, setResult] = useState<{ report: GrossProfitResult; parameters: URLSearchParams; scope: string } | null>(null);
    const [loading, setLoading] = useState(false);
    const [exporting, setExporting] = useState(false);
    const [error, setError] = useState('');
    const [exportError, setExportError] = useState('');
    const [streamPoint, setStreamPoint] = useState('');
    const [page, setPage] = useState(0);

    useEffect(() => {
        const controller = new AbortController();
        setOptionsError('');
        void api.get<GrossProfitOptions>(`${endpoint}/options`, { signal: controller.signal })
            .then(({ data }) => setOptions(data))
            .catch(cause => {
                if (!controller.signal.aborted) setOptionsError(errorText(cause, 'No se pudieron cargar los filtros.'));
            });
        return () => controller.abort();
    }, [optionsAttempt]);

    const select = (key: keyof typeof filters, value: string) => setFilters(current => ({
        ...current, [key]: value, ...(key === 'brandId' ? { modelId: '' } : {}),
    }));
    const models = options?.models.filter(model => !filters.brandId || String(model.brandId) === filters.brandId) ?? [];

    const generate = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setError('');
        const days = (calendarTime(filters.end) - calendarTime(filters.start)) / 86_400_000 + 1;
        if (!Number.isFinite(days) || days < 1 || days > maxDays) {
            setError(`Selecciona un período de hasta ${maxDays} días, con la fecha final igual o posterior a la inicial.`);
            return;
        }

        const parameters = new URLSearchParams(Object.entries(filters).filter(([, value]) => value !== ''));
        setLoading(true);
        setExportError('');
        try {
            const { data } = await api.get<GrossProfitResult>(endpoint, { params: parameters });
            const pointName = options?.points.find(point => String(point.id) === filters.branchId)?.name;
            const brandName = options?.brands.find(brand => String(brand.id) === filters.brandId)?.name;
            const modelName = options?.models.find(model => String(model.id) === filters.modelId)?.name;
            const technicianName = options?.technicians.find(technician => String(technician.id) === filters.technicianId)?.name;
            const scope = [pointName || 'Puntos autorizados', brandName, modelName, technicianName,
                filters.orderType && orderTypeLabel(filters.orderType)].filter(Boolean).join(' · ');
            setStreamPoint('');
            setPage(0);
            setResult({ report: data, parameters, scope });
        } catch (cause) {
            setError(errorText(cause, 'No se pudo generar el informe.'));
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
            if (data.type.split(';')[0] !== excelContentType || signature[0] !== 0x50 ||
                signature[1] !== 0x4b || signature[2] !== 0x03 || signature[3] !== 0x04) {
                setExportError('El servidor no devolvió un archivo Excel válido.');
                return;
            }
            const from = result.report.start.replace(/-/g, '');
            const to = result.report.end.replace(/-/g, '');
            downloadReport(data, `utilidad-bruta-${from}-${to}.xlsx`);
        } catch (cause) {
            setExportError(errorText(cause, 'No se pudo descargar el informe en Excel.'));
        } finally {
            setExporting(false);
        }
    };

    const report = result?.report;
    const streams = report?.points.find(point => String(point.branchId) === streamPoint)?.streams ?? report?.streams ?? [];
    const offset = page * pageSize;
    const totals = report?.totals;
    const cards = totals && [
        { label: 'Utilidad bruta de posventa', value: totals.grossProfit },
        { label: 'Utilidad de mercancía', value: totals.merchandiseProfit },
        { label: 'Mano de obra cliente', value: totals.customerLabor },
        { label: 'Mano de obra fábrica', value: totals.factoryLabor },
    ];

    return (
        <>
            <form onSubmit={generate} className={`${panel} space-y-3`}>
                <fieldset disabled={loading || !options} className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
                    <label className={label}>Desde
                        <input id="gross-start" type="date" className={control} value={filters.start} required onChange={event => select('start', event.target.value)} />
                    </label>
                    <label className={label}>Hasta
                        <input id="gross-end" type="date" className={control} value={filters.end} required onChange={event => select('end', event.target.value)} />
                    </label>
                    <label className={label}>Punto de servicio
                        <select id="gross-point" className={control} value={filters.branchId} onChange={event => select('branchId', event.target.value)}>
                            <option value="">Todos los puntos autorizados</option>
                            {options?.points.map(point => <option key={point.id} value={point.id}>{point.name}</option>)}
                        </select>
                    </label>
                    <label className={label}>Marca
                        <select id="gross-brand" className={control} value={filters.brandId} onChange={event => select('brandId', event.target.value)}>
                            <option value="">Todas las marcas</option>
                            {options?.brands.map(brand => <option key={brand.id} value={brand.id}>{brand.name}</option>)}
                        </select>
                    </label>
                    <label className={label}>Modelo
                        <select id="gross-model" className={control} value={filters.modelId} onChange={event => select('modelId', event.target.value)}>
                            <option value="">Todos los modelos</option>
                            {models.map(model => <option key={model.id} value={model.id}>{model.name}</option>)}
                        </select>
                    </label>
                    <label className={label}>Técnico de cabecera
                        <select id="gross-technician" className={control} value={filters.technicianId} onChange={event => select('technicianId', event.target.value)}>
                            <option value="">Todos los técnicos</option>
                            {options?.technicians.map(technician => <option key={technician.id} value={technician.id}>{technician.name}</option>)}
                        </select>
                    </label>
                    <label className={label}>Tipo de orden
                        <select id="gross-order-type" className={control} value={filters.orderType} onChange={event => select('orderType', event.target.value)}>
                            <option value="">Todos los tipos</option>
                            {options?.orderTypes.map(type => <option key={type} value={type}>{orderTypeLabel(type)}</option>)}
                        </select>
                    </label>
                </fieldset>
                <p className="text-sm text-slate-600">Modelo, tipo de orden y técnico filtran documentos vinculados al taller. Marca se aplica al producto en mercancía y al vehículo en mano de obra.</p>
                <button type="submit" disabled={loading || exporting || !options?.points.length} className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
                    {loading ? 'Generando…' : 'Generar informe'}
                </button>
                {!options && !optionsError && <p role="status" className="text-sm text-slate-600">Cargando opciones del informe…</p>}
                {options?.points.length === 0 && <p className="text-sm text-slate-600">No tienes puntos autorizados para consultar.</p>}
                {optionsError && <div role="alert" className="flex flex-wrap items-center gap-3 text-sm text-red-700">
                    {optionsError}<button type="button" className="font-semibold underline" onClick={() => setOptionsAttempt(value => value + 1)}>Volver a intentar</button>
                </div>}
                {error && <p role="alert" className="text-sm text-red-700">{error}</p>}
            </form>

            {report && totals && cards && <>
                <section aria-labelledby="gross-summary" className={`${panel} space-y-4`}>
                    <div className="flex flex-wrap items-start justify-between gap-2">
                        <div>
                            <h3 id="gross-summary" className="text-lg font-bold text-slate-800">Utilidad bruta de posventa</h3>
                            <p className="text-sm text-slate-600">{reportDate(report.start)} – {reportDate(report.end)} · {result?.scope}</p>
                        </div>
                        <button type="button" onClick={() => void exportReport()} disabled={loading || exporting} className={secondaryButton}>
                            <Download size={16} aria-hidden="true" /> {exporting ? 'Descargando…' : 'Descargar Excel'}
                        </button>
                    </div>
                    {exportError && <p role="alert" className="text-sm text-red-700">{exportError}</p>}
                    <dl className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
                        {cards.map(card => <div key={card.label} className="rounded-lg border border-slate-200 bg-slate-50 p-3">
                            <dt className="text-sm font-semibold text-slate-700">{card.label}</dt>
                            <dd className={`text-lg font-bold tabular-nums ${card.value === null ? 'text-amber-900' : 'text-slate-900'}`}>{money(card.value)}</dd>
                        </div>)}
                    </dl>
                    <dl className="grid grid-cols-2 gap-3 rounded-lg border border-slate-200 p-3 xl:grid-cols-4">
                        {([
                            [totals.dataIssues > 0 ? 'Venta neta registrada' : 'Ventas netas de mercancía', totals.netMerchandiseSales],
                            [totals.dataIssues > 0 ? 'Costo registrado' : 'Costo de mercancía', totals.merchandiseCost],
                            ['Mano de obra total', totals.totalLabor], ['Mano de obra fábrica valorada', totals.valuedFactoryLabor],
                        ] as const).map(([name, value]) => <div key={name}>
                            <dt className="text-sm text-slate-600">{name}</dt>
                            <dd className="font-semibold tabular-nums text-slate-900">{money(value)}</dd>
                        </div>)}
                    </dl>
                    <div className="space-y-1 text-sm text-slate-600">
                        <p>Las ventas netas excluyen IVA y descuentan devoluciones. La utilidad corresponde a posventa.</p>
                        <p>La mano de obra de fábrica exige reconocimiento confirmado y usa la tarifa vigente al realizar la revisión.</p>
                        <p>«Pendiente de datos» indica que falta información para calcular el valor. La mano de obra fábrica valorada muestra el importe verificable.</p>
                    </div>
                    {totals.dataIssues > 0 && <p className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-900">
                        Hay <strong>{numberFormat.format(totals.dataIssues)}</strong> {totals.dataIssues === 1 ? 'registro con incidencias' : 'registros con incidencias'}. Consulta el detalle para identificar los datos pendientes.
                    </p>}

                    {report.points.length > 0 && <div className="space-y-2">
                        <h4 className="font-semibold text-slate-800">Resultado por punto</h4>
                        <div role="region" aria-label="Resultado por punto" tabIndex={0} className={tableRegion}>
                            <table className="w-full min-w-[50rem] text-sm">
                                <thead className="bg-slate-50 text-slate-600"><tr>
                                    <th scope="col" className="px-3 py-2 text-left">Punto</th>
                                    <th scope="col" className={valueCell}>Mercancía neta</th><th scope="col" className={valueCell}>Costo de mercancía</th>
                                    <th scope="col" className={valueCell}>Utilidad de mercancía</th><th scope="col" className={valueCell}>Mano de obra total</th>
                                    <th scope="col" className={valueCell}>Utilidad bruta</th><th scope="col" className={valueCell}>Incidencias</th>
                                </tr></thead>
                                <tbody className="divide-y divide-slate-200">{report.points.map(point => <tr key={point.branchId}>
                                    <th scope="row" className="px-3 py-2 text-left font-medium">{point.branchName}</th>
                                    <td className={valueCell}>{recordedAmount(point.totals.netMerchandiseSales, point.totals.dataIssues > 0, 'Venta neta registrada')}</td>
                                    <td className={valueCell}>{recordedAmount(point.totals.merchandiseCost, point.totals.dataIssues > 0, 'Costo registrado')}</td>
                                    <td className={valueCell}>{money(point.totals.merchandiseProfit)}</td><td className={valueCell}>{money(point.totals.totalLabor)}</td>
                                    <td className={`${valueCell} font-semibold`}>{money(point.totals.grossProfit)}</td><td className={valueCell}>{numberFormat.format(point.totals.dataIssues)}</td>
                                </tr>)}</tbody>
                            </table>
                        </div>
                    </div>}
                </section>

                <section aria-labelledby="gross-streams" className={`${panel} space-y-3`}>
                    <header className="flex flex-wrap items-end justify-between gap-3">
                        <h3 id="gross-streams" className="text-lg font-bold text-slate-800">Corrientes de mercancía</h3>
                        <label className={`${label} w-full sm:w-56`}>Desglose
                            <select id="gross-stream-point" className={control} value={streamPoint} onChange={event => setStreamPoint(event.target.value)}>
                                <option value="">Consolidado de la consulta</option>
                                {report.points.map(point => <option key={point.branchId} value={point.branchId}>{point.branchName}</option>)}
                            </select>
                        </label>
                    </header>
                    <div role="region" aria-label="Corrientes de mercancía" tabIndex={0} className={tableRegion}>
                        <table className="w-full min-w-[42rem] text-sm">
                            <thead className="bg-slate-50 text-slate-600"><tr>
                                <th scope="col" className="px-3 py-2 text-left">Corriente</th>
                                <th scope="col" className={valueCell}>Venta neta</th><th scope="col" className={valueCell}>Costo</th>
                                <th scope="col" className={valueCell}>Utilidad</th><th scope="col" className={valueCell}>Margen</th><th scope="col" className={valueCell}>Incidencias</th>
                            </tr></thead>
                            <tbody className="divide-y divide-slate-200">{streams.map(stream => <tr key={stream.code}>
                                <th scope="row" className="px-3 py-2 text-left font-medium">{stream.label}</th>
                                <td className={valueCell}>{recordedAmount(stream.netSales, stream.issues > 0, 'Venta neta registrada')}</td>
                                <td className={valueCell}>{recordedAmount(stream.cost, stream.issues > 0, 'Costo registrado')}</td>
                                <td className={valueCell}>{money(stream.profit)}</td><td className={valueCell}>{margin(stream.marginPercent, stream.issues)}</td>
                                <td className={valueCell}>{numberFormat.format(stream.issues)}</td>
                            </tr>)}</tbody>
                        </table>
                    </div>
                </section>

                <section aria-labelledby="gross-lines" className={`${panel} space-y-3`}>
                    <div>
                        <h3 id="gross-lines" className="text-lg font-bold text-slate-800">Detalle por documento</h3>
                        <p className="text-sm text-slate-600">Hora de Colombia. {report.lineCount > report.lines.length && `La pantalla muestra ${numberFormat.format(report.lines.length)} de ${numberFormat.format(report.lineCount)} líneas recientes. El Excel incluye la consulta completa.`}</p>
                    </div>
                    {report.lines.length === 0 ? <p className="text-sm text-slate-600">Sin documentos para los filtros seleccionados.</p> : <div role="region" aria-label="Líneas del informe" tabIndex={0} className={tableRegion}>
                        <table className="w-full min-w-[54rem] text-sm">
                            <thead className="bg-slate-50 text-slate-600"><tr>
                                <th scope="col" className="px-3 py-2 text-left">Documento y origen</th><th scope="col" className="px-3 py-2 text-left">Fecha y punto</th>
                                <th scope="col" className="px-3 py-2 text-left">OT</th><th scope="col" className="px-3 py-2 text-left">Referencia</th>
                                <th scope="col" className={valueCell}>Valor neto</th><th scope="col" className={valueCell}>Costo</th><th scope="col" className="px-3 py-2 text-left">Incidencia</th>
                            </tr></thead>
                            <tbody className="divide-y divide-slate-200">{report.lines.slice(offset, offset + pageSize).map((line, index) => <tr key={`${line.source}-${line.documentId}-${offset + index}`}>
                                <th scope="row" className="px-3 py-2 text-left font-medium">{line.documentNumber}<span className="block text-xs font-normal text-slate-600">{line.source}</span></th>
                                <td className="whitespace-nowrap px-3 py-2">{lineDate(line.date)}<span className="block text-xs text-slate-600">{line.branchName}</span></td>
                                <td className="px-3 py-2">{line.orderNumber || '—'}</td>
                                <td className="px-3 py-2">{line.reference}<span className="block text-xs text-slate-600">{[line.classification, line.stream].filter(Boolean).join(' · ')}</span></td>
                                <td className={valueCell}>{money(line.netAmount)}</td><td className={valueCell}>{lineCost(line)}</td>
                                <td className="px-3 py-2 text-sm text-slate-700">{line.issue || '—'}</td>
                            </tr>)}</tbody>
                        </table>
                    </div>}
                    {report.lines.length > pageSize && <nav aria-label="Páginas de líneas del informe" className="flex flex-wrap items-center justify-between gap-2">
                        <p aria-live="polite" className="text-sm text-slate-600">Filas {offset + 1}–{Math.min(offset + pageSize, report.lines.length)} de {report.lines.length}</p>
                        <div className="flex gap-2">
                            <button type="button" className={secondaryButton} disabled={page === 0} onClick={() => setPage(page - 1)}>Anterior</button>
                            <button type="button" className={secondaryButton} disabled={offset + pageSize >= report.lines.length} onClick={() => setPage(page + 1)}>Siguiente</button>
                        </div>
                    </nav>}
                </section>
            </>}
        </>
    );
};

export default GrossProfitReport;
