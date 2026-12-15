import { useEffect, useRef, useState } from 'react';
import type { ChangeEvent, FormEvent } from 'react';
import { isAxiosError } from 'axios';
import { Download } from 'lucide-react';
import api from '../api/axios';
import { downloadReport } from '../utils/workshopReports';

interface Point { id: number; name: string; costCenter: string | null }
interface Options { defaultMonth: string; points: Point[] }
interface Expenses { afterSales: number; sales: number; administration: number; collections: number; total: number }

interface AbsorptionRow {
    branchId: number | null;
    branchName: string;
    costCenter: string | null;
    grossProfit: number | null;
    expenses: Expenses | null;
    phase1Percent: number | null;
    phase2Percent: number | null;
    phase3Percent: number | null;
    salesComplete: boolean;
    serviceComplete: boolean;
    expensesComplete: boolean;
    issues: string[];
}

interface AbsorptionResponse {
    month: string;
    consolidated: AbsorptionRow | null;
    points: AbsorptionRow[];
    centralExpenses: Expenses | null;
    issueCount: number;
    issues: string[];
    expenseLineCount: number;
    excludedLineCount: number;
}

interface AbsorptionRequest {
    month: string;
    branchId: number | null;
    expenseCsv: string | null;
    export: boolean;
}

const endpoint = '/reports/post-sales-absorption';
const maxCsvBytes = 1024 * 1024;
const excelContentType = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';
const panel = 'rounded-xl border border-slate-200 bg-white p-4 shadow-sm';
const control = 'w-full min-w-0 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-800 focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:bg-slate-50';
const label = 'block space-y-1 text-sm font-medium text-slate-700';
const secondary = 'inline-flex min-h-10 items-center justify-center gap-2 rounded-lg border border-slate-300 px-3 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50';
const tableRegion = 'overflow-x-auto rounded-lg border border-slate-200';
const valueCell = 'whitespace-nowrap px-3 py-2 text-right tabular-nums';
const pending = 'Pendiente de datos';
const currency = new Intl.NumberFormat('es-CO', { style: 'currency', currency: 'COP', currencyDisplay: 'code', maximumFractionDigits: 2, minimumFractionDigits: 0 });
const number = new Intl.NumberFormat('es-CO', { maximumFractionDigits: 2 });
const monthFormatter = new Intl.DateTimeFormat('es-CO', { month: 'long', year: 'numeric', timeZone: 'UTC' });

const money = (value: number | null) => value === null ? pending : currency.format(value);
const validMonth = (value: string) => /^\d{4}-(0[1-9]|1[0-2])$/.test(value);
const complete = (row: AbsorptionRow) =>
    row.salesComplete && row.serviceComplete && row.expensesComplete && row.grossProfit !== null;

function message(error: unknown, fallback: string) {
    if (!isAxiosError<{ message?: string }>(error)) return fallback;
    if (error.response?.status === 403) return 'Este informe requiere el rol Admin y el permiso de Reportes en tu empresa.';
    return error.response?.data?.message || fallback;
}

function phase(value: number | null, coverageComplete: boolean) {
    if (value === null) return <span className="text-slate-600">{coverageComplete ? 'Sin base' : pending}</span>;
    const covered = value >= 100;
    return <span className={`font-semibold ${covered ? 'text-emerald-800' : 'text-amber-800'}`}>
        {value >= 99.995 && value < 100 ? '< 100 %' : `${number.format(value)} %`}
        <span className="block text-xs font-normal">{covered ? 'Cubre' : 'Por debajo de 100 %'}</span>
    </span>;
}

const PostSalesAbsorptionReport = () => {
    const [options, setOptions] = useState<Options | null>(null);
    const [optionsError, setOptionsError] = useState('');
    const [optionsAttempt, setOptionsAttempt] = useState(0);
    const [month, setMonth] = useState('');
    const [branchId, setBranchId] = useState('');
    const [file, setFile] = useState<File | null>(null);
    const input = useRef<HTMLInputElement>(null);
    const [fileError, setFileError] = useState('');
    const [result, setResult] = useState<{ report: AbsorptionResponse; request: AbsorptionRequest; fileName?: string } | null>(null);
    const [loading, setLoading] = useState(false);
    const [exporting, setExporting] = useState(false);
    const [templating, setTemplating] = useState(false);
    const [reportError, setReportError] = useState('');
    const [templateError, setTemplateError] = useState('');
    const [exportError, setExportError] = useState('');

    useEffect(() => {
        const controller = new AbortController();
        setOptionsError('');
        void api.get<Options>(`${endpoint}/options`, { signal: controller.signal })
            .then(({ data }) => {
                setOptions(data);
                setMonth(data.defaultMonth);
            })
            .catch(error => {
                if (!controller.signal.aborted) setOptionsError(message(error, 'No se pudieron cargar los puntos y el mes.'));
            });
        return () => controller.abort();
    }, [optionsAttempt]);

    const removeFile = () => {
        if (input.current) input.current.value = '';
        setFileError('');
        setFile(null);
    };

    const selectFile = (event: ChangeEvent<HTMLInputElement>) => {
        const selected = event.target.files?.[0];
        setFileError('');
        setFile(null);
        if (!selected) return;
        if (!/\.csv$/i.test(selected.name) || selected.size === 0 || selected.size > maxCsvBytes) {
            event.target.value = '';
            setFileError('Selecciona un CSV con contenido y de hasta 1 MB.');
            return;
        }
        setFile(selected);
    };

    const downloadTemplate = async () => {
        if (!validMonth(month)) return;
        setTemplateError('');
        setTemplating(true);
        try {
            const { data } = await api.get<Blob>(`${endpoint}/template`, { params: { month }, responseType: 'blob' });
            if (data.type.split(';')[0] !== 'text/csv' || data.size === 0) {
                setTemplateError('El servidor no devolvió una plantilla CSV válida.');
                return;
            }
            downloadReport(data, `plantilla-absorcion-posventa-${month}.csv`);
        } catch (error) {
            setTemplateError(message(error, 'No se pudo descargar la plantilla.'));
        } finally {
            setTemplating(false);
        }
    };

    const generate = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setReportError('');
        if (!validMonth(month)) {
            setReportError('Selecciona el mes del informe.');
            return;
        }
        setLoading(true);
        setExportError('');
        try {
            const csv = file ? await file.text() : null;
            if (csv !== null && !csv.trim()) {
                setReportError('El CSV seleccionado está vacío.');
                return;
            }
            const request = { month, branchId: branchId ? Number(branchId) : null, expenseCsv: csv, export: false };
            const { data } = await api.post<AbsorptionResponse>(endpoint, request);
            setResult({ report: data, request, fileName: file?.name });
        } catch (error) {
            setReportError(message(error, 'No se pudo leer el CSV o generar el informe.'));
        } finally {
            setLoading(false);
        }
    };

    const exportReport = async () => {
        if (!result) return;
        setExportError('');
        setExporting(true);
        try {
            const { data } = await api.post<Blob>(endpoint, { ...result.request, export: true }, { responseType: 'blob' });
            const signature = new Uint8Array(await data.slice(0, 4).arrayBuffer());
            if (data.type.split(';')[0] !== excelContentType || signature[0] !== 0x50 || signature[1] !== 0x4b ||
                signature[2] !== 0x03 || signature[3] !== 0x04) {
                setExportError('El servidor no devolvió un archivo Excel válido.');
                return;
            }
            downloadReport(data, `absorcion-posventa-${result.report.month}.xlsx`);
        } catch (error) {
            setExportError(message(error, 'No se pudo descargar el informe en Excel.'));
        } finally {
            setExporting(false);
        }
    };

    const report = result?.report;
    const rows = report?.consolidated ? [report.consolidated, ...report.points] : report?.points ?? [];
    const central = report?.centralExpenses;

    return (
        <>
            <form onSubmit={generate} className={`${panel} space-y-3`}>
                <fieldset disabled={!options || loading} className="grid gap-3 md:grid-cols-[1fr_1.25fr_2fr]">
                    <label className={label}>Mes contable
                        <input type="month" id="absorption-month" className={control} required value={month} onChange={event => setMonth(event.target.value)} />
                    </label>
                    <label className={label}>Punto de servicio
                        <select id="absorption-point" className={control} value={branchId} onChange={event => setBranchId(event.target.value)}>
                            <option value="">Todos los puntos · Consolidado</option>
                            {options?.points.map(point => <option key={point.id} value={point.id}>{point.name}{point.costCenter ? ` · ${point.costCenter}` : ''}</option>)}
                        </select>
                    </label>
                    <div>
                        <label className={label}>CSV de gastos del ERP (opcional)
                            <input ref={input} type="file" id="absorption-csv" accept=".csv,text/csv" className={`${control} file:mr-2 file:rounded file:border-0 file:bg-slate-100 file:px-2 file:py-0.5 file:text-slate-700`} onChange={selectFile} />
                        </label>
                        {(file || fileError) && <button type="button" onClick={removeFile} className="mt-1 text-sm font-semibold text-blue-700 underline">{file ? 'Quitar CSV' : 'Continuar sin CSV'}</button>}
                    </div>
                </fieldset>

                <p className="text-sm text-slate-600">Usa el CSV mensual del ERP. Incluye una fila CIERRE por cada centro de costo y una CIERRE sin centro para certificar el gasto central, incluso si es cero. Kassa usa el archivo solo durante la consulta.</p>
                <details className="text-sm text-slate-600">
                    <summary className="cursor-pointer font-semibold text-slate-700">Cómo llenar la plantilla</summary>
                    <ul className="mt-1 list-disc space-y-1 pl-5">
                        <li>En cada CIERRE, conserva el punto de la plantilla, indica la cobertura de ventas, servicio y gastos con SI o NO y anota el total de control del ERP antes de exclusiones.</li>
                        <li>En las filas GASTO, registra una fecha del mes y el importe neto en COP, con la cuenta, el documento, la línea y el estado.</li>
                    </ul>
                </details>
                <div className="flex flex-wrap items-center gap-3">
                    <button type="submit" disabled={!options?.points.length || loading || exporting || Boolean(fileError)} className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
                        {loading ? 'Generando…' : 'Generar informe'}
                    </button>
                    <button type="button" disabled={!options || !validMonth(month) || templating} onClick={() => void downloadTemplate()} className={secondary}>
                        <Download size={16} aria-hidden="true" /> {templating ? 'Descargando…' : 'Descargar plantilla CSV'}
                    </button>
                </div>
                {!options && !optionsError && <p role="status" className="text-sm text-slate-600">Cargando mes y puntos de servicio…</p>}
                {options?.points.length === 0 && <p className="text-sm text-slate-600">No hay puntos disponibles para el informe.</p>}
                {optionsError && <div role="alert" className="flex flex-wrap items-center gap-3 text-sm text-red-700">
                    {optionsError}<button type="button" className="font-semibold underline" onClick={() => setOptionsAttempt(value => value + 1)}>Volver a intentar</button>
                </div>}
                {[fileError, reportError, templateError].filter(Boolean).map((error, index) => <p key={index} role="alert" className="text-sm text-red-700">{error}</p>)}
            </form>

            {report && <section aria-labelledby="absorption-summary" className={`${panel} space-y-3`}>
                <div className="flex flex-wrap items-start justify-between gap-2">
                    <div>
                        <h3 id="absorption-summary" className="text-lg font-bold text-slate-800">Absorción de posventa</h3>
                        <p className="text-sm text-slate-600">{monthFormatter.format(new Date(`${report.month}-01T00:00:00Z`))} · {result?.fileName ?? 'Consulta sin CSV'}</p>
                    </div>
                    <button type="button" onClick={() => void exportReport()} disabled={loading || exporting} className={secondary}>
                        <Download size={16} aria-hidden="true" /> {exporting ? 'Descargando…' : 'Descargar Excel'}
                    </button>
                </div>
                {exportError && <p role="alert" className="text-sm text-red-700">{exportError}</p>}
                <div className="space-y-1 text-sm text-slate-600">
                    <p>Gastos netos en COP. Las cuentas excluidas por configuración y los documentos marcados con error quedan fuera del cálculo.</p>
                    <p>El 100 % indica cobertura del gasto de la fase. El consolidado se calcula sobre los montos totales e incluye el gasto central.</p>
                </div>
                {rows.length === 0 ? <p className="rounded-lg bg-slate-50 p-3 text-sm text-slate-600">Sin datos de puntos para el mes seleccionado.</p> : (
                    <div role="region" aria-label="Fases de absorción por punto" tabIndex={0} className={tableRegion}>
                        <table className="w-full min-w-[55rem] text-sm">
                            <thead className="bg-slate-50 text-slate-600"><tr>
                                <th scope="col" className="px-3 py-2 text-left">Punto / centro de costo</th>
                                <th scope="col" className={valueCell}>Utilidad bruta</th><th scope="col" className={valueCell}>Gasto total</th>
                                <th scope="col" className="px-3 py-2 text-left">Cobertura de datos</th>
                                <th scope="col" className={valueCell}>Fase 1 · Posventa</th><th scope="col" className={valueCell}>Fase 2 · Operación</th>
                                <th scope="col" className={valueCell}>Fase 3 · Absorción total</th>
                            </tr></thead>
                            <tbody className="divide-y divide-slate-200">{rows.map(row => <tr key={row.branchId ?? 'consolidated'}>
                                <th scope="row" className="px-3 py-2 text-left font-medium">
                                    {row.branchName}{row.branchId !== null && <span className="block text-xs font-normal text-slate-600">{row.costCenter || 'Sin centro de costo'}</span>}
                                    {row.issues.length > 0 && <details className="mt-1 text-xs font-normal normal-case text-amber-800">
                                        <summary className="cursor-pointer">{row.issues.length === 1 ? 'Ver incidencia' : `Ver ${row.issues.length} incidencias`}</summary>
                                        <ul className="mt-1 list-disc space-y-1 pl-4">{row.issues.map((issue, index) => <li key={index}>{issue}</li>)}</ul>
                                    </details>}
                                </th>
                                <td className={valueCell}>{money(row.grossProfit)}</td><td className={valueCell}>{money(row.expenses?.total ?? null)}</td>
                                <td className="whitespace-nowrap px-3 py-2 text-xs text-slate-700">
                                    <span className="block">Ventas {row.salesComplete ? 'Sí' : 'No'}</span>
                                    <span className="block">Servicio {row.serviceComplete ? 'Sí' : 'No'}</span>
                                    <span className="block">Gastos {row.expensesComplete ? 'Sí' : 'No'}</span>
                                </td>
                                <td className={valueCell}>{phase(row.phase1Percent, complete(row))}</td>
                                <td className={valueCell}>{phase(row.phase2Percent, complete(row))}</td>
                                <td className={valueCell}>{phase(row.phase3Percent, complete(row))}</td>
                            </tr>)}</tbody>
                        </table>
                    </div>
                )}
                <p className="text-sm text-slate-600">Fase 1 usa el gasto de posventa. Fase 2 suma ventas. Fase 3 suma también administración y cartera.</p>
                <p className="text-sm text-slate-600">{number.format(report.expenseLineCount)} filas de gasto · {number.format(report.excludedLineCount)} excluidas.</p>
                {report.issueCount > 0 && <details className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-900">
                    <summary className="cursor-pointer font-semibold">{number.format(report.issueCount)} {report.issueCount === 1 ? 'incidencia del informe' : 'incidencias del informe'}</summary>
                    {report.issues.length > 0 && <ul className="mt-2 list-disc space-y-1 pl-4">{report.issues.map((issue, index) => <li key={index}>{issue}</li>)}</ul>}
                </details>}

                {(central || rows.some(row => row.expenses !== null)) && <details className="rounded-lg border border-slate-200 p-3 text-sm text-slate-700">
                    <summary className="cursor-pointer font-semibold">Gastos por área{central ? ` · Gasto central ${money(central.total)}` : ''}</summary>
                    <div role="region" aria-label="Gastos por área" tabIndex={0} className={`mt-2 ${tableRegion}`}>
                        <table className="w-full min-w-[42rem]">
                            <thead className="bg-slate-50 text-slate-600"><tr>
                                <th scope="col" className="px-3 py-2 text-left">Punto</th><th scope="col" className={valueCell}>Posventa</th>
                                <th scope="col" className={valueCell}>Ventas</th><th scope="col" className={valueCell}>Administración</th>
                                <th scope="col" className={valueCell}>Cartera</th><th scope="col" className={valueCell}>Total</th>
                            </tr></thead>
                            <tbody className="divide-y divide-slate-200">{[
                                ...rows.map(row => ({ name: row.branchName, key: row.branchId ?? 'consolidated', expenses: row.expenses })),
                                ...(central ? [{ name: 'Gasto central', key: 'central', expenses: central }] : []),
                            ].map(row => <tr key={row.key}>
                                <th scope="row" className="px-3 py-2 text-left font-medium">{row.name}</th>
                                <td className={valueCell}>{money(row.expenses?.afterSales ?? null)}</td><td className={valueCell}>{money(row.expenses?.sales ?? null)}</td>
                                <td className={valueCell}>{money(row.expenses?.administration ?? null)}</td><td className={valueCell}>{money(row.expenses?.collections ?? null)}</td>
                                <td className={valueCell}>{money(row.expenses?.total ?? null)}</td>
                            </tr>)}</tbody>
                        </table>
                    </div>
                </details>}
            </section>}
        </>
    );
};

export default PostSalesAbsorptionReport;
