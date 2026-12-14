import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { isAxiosError } from 'axios';
import { Edit, Plus, Trash } from 'lucide-react';
import Swal from 'sweetalert2';
import api from '../api/axios';

const endpoint = '/technician-availability';
const queryDays = 93;
const recurrenceDays = 366;
const dayMs = 86_400_000;
const categories = {
    VACACIONES: 'Vacaciones',
    INCAPACIDAD: 'Incapacidad',
    CAPACITACION: 'Capacitación',
    OTRA: 'Otra',
} as const;
type Category = keyof typeof categories;
type PeriodKind = 'shifts' | 'absences';
const periodLabels = {
    shifts: { heading: 'Turnos', singular: 'turno', empty: 'Sin turnos en este período.', create: 'Nuevo turno' },
    absences: { heading: 'Ausencias', singular: 'ausencia', empty: 'Sin ausencias en este período.', create: 'Nueva ausencia' },
};
const weekdays = ['Domingo', 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado'];
const weekdayOrder = [1, 2, 3, 4, 5, 6, 0];
const control = 'w-full min-w-0 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-800 focus:outline-none focus:ring-2 focus:ring-blue-500';
const primary = 'inline-flex min-h-10 items-center justify-center gap-2 rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50';
const panel = 'rounded-xl border border-slate-200 bg-white p-4';
const dateOnly = new Intl.DateTimeFormat('es-CO', { dateStyle: 'medium', timeZone: 'UTC' });
const dateTime = new Intl.DateTimeFormat('es-CO', {
    year: 'numeric', month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit', hourCycle: 'h23', timeZone: 'UTC',
});

interface Point { id: number; name: string; isActive?: boolean }
interface Technician {
    id: number;
    name: string;
    scheduledMinutes: number;
    absenceMinutes: number;
    availableMinutes: number;
    canSchedule?: boolean;
}
interface Period {
    id: number;
    technicianId: number;
    startsAt: string;
    endsAt: string;
    category?: Category;
}
interface Filters { branchId: string; from: string; to: string }
interface Availability {
    branchId: number;
    from: string;
    to: string;
    technicians: Technician[];
    shifts: Period[];
    absences: Period[];
}
interface Draft {
    kind: PeriodKind;
    id?: number;
    technicianId: string;
    startsAt: string;
    endsAt: string;
    category: Category | '';
    repeat: boolean;
    repeatUntil: string;
    daysOfWeek: number[];
}

function initialFilters(): Filters {
    const parts = new Intl.DateTimeFormat('es-CO', {
        year: 'numeric', month: '2-digit', day: '2-digit', timeZone: 'America/Bogota',
    }).formatToParts(new Date());
    const today = ['year', 'month', 'day'].map(type => parts.find(part => part.type === type)?.value).join('-');
    const lastDay = new Date(Date.parse(`${today}T00:00:00Z`) + 6 * dayMs).toISOString().slice(0, 10);
    return { branchId: '', from: today, to: lastDay };
}

// These UTC calculations preserve calendar and wall-clock values independently of the browser's time zone.
const wallClock = (value: string) => Date.parse(`${value}Z`);
const daysBetween = (from: string, to: string) => (wallClock(`${to}T00:00`) - wallClock(`${from}T00:00`)) / dayMs;
const formatDate = (value: string) => dateOnly.format(wallClock(`${value}T00:00`));
const formatPeriodTime = (value: string) => dateTime.format(wallClock(value.slice(0, 16)));
const formatDuration = (minutes: number) => minutes < 60 ? `${minutes} min` : `${Math.floor(minutes / 60)} h${minutes % 60 ? ` ${minutes % 60} min` : ''}`;

function errorMessage(error: unknown, fallback: string) {
    if (!isAxiosError<{ message?: string; detail?: string }>(error)) return fallback;
    const status = error.response?.status;
    if (status === 403) return 'Tu usuario no puede realizar esta operación en el punto seleccionado.';
    if (status === 400 || status === 404 || status === 409) {
        return error.response?.data?.message || error.response?.data?.detail || fallback;
    }
    return fallback;
}

const TechnicianAvailability = () => {
    const [filters, setFilters] = useState(initialFilters);
    const [query, setQuery] = useState<Filters | null>(null);
    const [points, setPoints] = useState<Point[]>([]);
    const [pointsLoading, setPointsLoading] = useState(true);
    const [pointsError, setPointsError] = useState('');
    const [pointsAttempt, setPointsAttempt] = useState(0);
    const [data, setData] = useState<Availability | null>(null);
    const [loading, setLoading] = useState(false);
    const [filterError, setFilterError] = useState('');
    const [loadError, setLoadError] = useState('');
    const [actionMessage, setActionMessage] = useState<{ text: string; error?: boolean } | null>(null);
    const [technicianFilter, setTechnicianFilter] = useState('');
    const [draft, setDraft] = useState<Draft | null>(null);
    const [draftError, setDraftError] = useState('');
    const [saving, setSaving] = useState(false);
    const dialog = useRef<HTMLDialogElement>(null);

    useEffect(() => {
        const controller = new AbortController();
        setPointsLoading(true);
        setPointsError('');
        void api.get<Point[]>(`${endpoint}/points`, { signal: controller.signal })
            .then(({ data: availablePoints }) => {
                setPoints(availablePoints);
                const firstPoint = availablePoints.find(point => point.isActive !== false) ?? availablePoints[0];
                if (firstPoint) {
                    const firstQuery = { ...initialFilters(), branchId: String(firstPoint.id) };
                    setFilters(firstQuery);
                    setQuery(firstQuery);
                }
            })
            .catch(error => {
                if (!controller.signal.aborted) setPointsError(errorMessage(error, 'No se pudieron cargar los puntos.'));
            })
            .finally(() => { if (!controller.signal.aborted) setPointsLoading(false); });
        return () => controller.abort();
    }, [pointsAttempt]);

    useEffect(() => {
        if (!query) return;
        const controller = new AbortController();
        setLoading(true);
        setLoadError('');
        void api.get<Availability>(endpoint, { params: query, signal: controller.signal })
            .then(({ data: availability }) => {
                setData(availability);
                setTechnicianFilter(current => availability.technicians.some(technician => String(technician.id) === current) ? current : '');
            })
            .catch(error => {
                if (!controller.signal.aborted) setLoadError(errorMessage(error, 'No se pudo consultar la disponibilidad.'));
            })
            .finally(() => { if (!controller.signal.aborted) setLoading(false); });
        return () => controller.abort();
    }, [query]);

    const editorOpen = draft !== null;
    useEffect(() => {
        if (editorOpen && !dialog.current?.open) dialog.current?.showModal();
    }, [editorOpen]);

    const point = points.find(item => String(item.id) === query?.branchId);
    const isCurrentQuery = query?.branchId === filters.branchId && query.from === filters.from && query.to === filters.to;
    const canWrite = isCurrentQuery && point?.isActive !== false && !loading && !saving;
    const technicians = data?.technicians ?? [];
    const visibleTechnicians = technicians.filter(technician => !technicianFilter || String(technician.id) === technicianFilter);
    const technicianNames = new Map(technicians.map(technician => [technician.id, technician.name]));

    const refresh = (next: Filters) => {
        setData(null);
        setQuery({ ...next });
    };

    const consult = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        setFilterError('');
        setActionMessage(null);
        const days = daysBetween(filters.from, filters.to);
        if (!filters.branchId || !Number.isFinite(days) || days < 0 || days >= queryDays) {
            setFilterError(`Selecciona un punto y un período de hasta ${queryDays} días, con la fecha final igual o posterior a la inicial.`);
            return;
        }
        refresh(filters);
    };

    const openEditor = (kind: PeriodKind, existing?: Period) => {
        if (!query) return;
        const availableTechnicians = visibleTechnicians.filter(technician => technician.canSchedule !== false);
        const selectedTechnician = availableTechnicians.length === 1 ? availableTechnicians[0] : undefined;
        setActionMessage(null);
        setDraftError('');
        setDraft({
            kind,
            id: existing?.id,
            technicianId: existing ? String(existing.technicianId) : selectedTechnician ? String(selectedTechnician.id) : '',
            startsAt: existing?.startsAt.slice(0, 16) ?? `${query.from}T08:00`,
            endsAt: existing?.endsAt.slice(0, 16) ?? `${query.from}T12:00`,
            category: existing?.category ?? '',
            repeat: false,
            repeatUntil: query.to,
            daysOfWeek: [1, 2, 3, 4, 5],
        });
    };

    const save = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!draft || !query || saving) return;
        const duration = wallClock(draft.endsAt) - wallClock(draft.startsAt);
        if (!draft.technicianId || !Number.isFinite(duration) || duration <= 0) {
            setDraftError('Selecciona al técnico y una hora de fin posterior a la de inicio.');
            return;
        }
        if (draft.kind === 'shifts' && duration > dayMs) {
            setDraftError('Cada turno puede durar hasta 24 horas.');
            return;
        }
        if (draft.repeat) {
            const days = daysBetween(draft.startsAt.slice(0, 10), draft.repeatUntil);
            if (!Number.isFinite(days) || days < 0 || days >= recurrenceDays || draft.daysOfWeek.length === 0) {
                setDraftError(`Selecciona los días y una fecha de repetición dentro de ${recurrenceDays} días desde el inicio.`);
                return;
            }
            const firstDay = new Date(wallClock(draft.startsAt)).getUTCDay();
            if (!draft.daysOfWeek.some(day => (day - firstDay + 7) % 7 <= days)) {
                setDraftError('Ninguno de los días elegidos ocurre dentro del período de repetición.');
                return;
            }
        }

        const payload = {
            branchId: Number(query.branchId),
            technicianId: Number(draft.technicianId),
            startsAt: draft.startsAt,
            endsAt: draft.endsAt,
            ...(draft.kind === 'absences' && { category: draft.category }),
            ...(draft.repeat && { repeatUntil: draft.repeatUntil, daysOfWeek: draft.daysOfWeek }),
        };
        setSaving(true);
        setDraftError('');
        try {
            const path = `${endpoint}/${draft.kind}`;
            if (draft.id) await api.put(`${path}/${draft.id}`, payload);
            else await api.post(path, payload);
            setDraft(null);
            const message = draft.kind === 'absences' ? 'Ausencia guardada.' : draft.repeat ? 'Turnos guardados.' : 'Turno guardado.';
            setActionMessage({ text: message });
            refresh(query);
        } catch (error) {
            setDraftError(errorMessage(error, 'No se pudo guardar el registro.'));
        } finally {
            setSaving(false);
        }
    };

    const cancel = async (kind: PeriodKind, period: Period) => {
        if (!query || saving) return;
        const label = periodLabels[kind].singular;
        const confirmation = await Swal.fire({
            title: `¿Anular ${kind === 'shifts' ? 'el' : 'la'} ${label}?`,
            text: `${technicianNames.get(period.technicianId) ?? 'Técnico'} · ${formatPeriodTime(period.startsAt)}`,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Anular registro',
            cancelButtonText: 'Volver',
            focusCancel: true,
        });
        if (!confirmation.isConfirmed) return;
        setSaving(true);
        setActionMessage(null);
        try {
            await api.delete(`${endpoint}/${kind}/${period.id}`, { params: { branchId: query.branchId } });
            setActionMessage({ text: 'Registro anulado.' });
            refresh(query);
        } catch (error) {
            setActionMessage({ text: errorMessage(error, 'No se pudo anular el registro.'), error: true });
        } finally {
            setSaving(false);
        }
    };

    if (pointsLoading) return <p role="status" className="text-sm text-slate-600">Cargando puntos…</p>;
    if (pointsError) return <div role="alert" className={`${panel} flex flex-wrap items-center justify-between gap-3 text-sm text-red-700`}>
        {pointsError}
        <button type="button" className="font-semibold underline" onClick={() => setPointsAttempt(value => value + 1)}>Volver a intentar</button>
    </div>;
    if (points.length === 0) return <p className={`${panel} text-sm text-slate-600`}>No tienes puntos disponibles para consultar turnos y ausencias.</p>;

    return (
        <div className="space-y-5">
            <form onSubmit={consult} className={`${panel} grid gap-3 sm:grid-cols-2 lg:grid-cols-[minmax(0,1.6fr)_1fr_1fr_auto] lg:items-end`}>
                <label className="space-y-1 text-sm font-medium text-slate-700">
                    <span>Punto de servicio</span>
                    <select id="availability-point" className={control} value={filters.branchId} onChange={event => setFilters({ ...filters, branchId: event.target.value })} required>
                        {points.map(item => <option key={item.id} value={item.id}>{item.name}{item.isActive === false ? ' (inactivo)' : ''}</option>)}
                    </select>
                </label>
                <label className="space-y-1 text-sm font-medium text-slate-700">
                    <span>Desde</span>
                    <input id="availability-from" type="date" className={control} value={filters.from} onChange={event => setFilters({ ...filters, from: event.target.value })} required />
                </label>
                <label className="space-y-1 text-sm font-medium text-slate-700">
                    <span>Hasta</span>
                    <input id="availability-to" type="date" className={control} value={filters.to} onChange={event => setFilters({ ...filters, to: event.target.value })} required />
                </label>
                <button type="submit" className={primary} disabled={loading || saving}>Consultar</button>
                {filterError && <p role="alert" className="col-span-full text-sm text-red-700">{filterError}</p>}
            </form>

            {loading && <p role="status" className="text-sm text-slate-600">Consultando disponibilidad…</p>}
            {loadError && <p role="alert" className="text-sm text-red-700">{loadError}</p>}
            {actionMessage && <p role={actionMessage.error ? 'alert' : 'status'} className={`text-sm ${actionMessage.error ? 'text-red-700' : 'text-emerald-800'}`}>{actionMessage.text}</p>}

            {data && query && (
                <>
                    <section className={panel} aria-labelledby="availability-summary">
                        <header className="mb-3 flex flex-wrap items-end justify-between gap-3">
                            <div>
                                <h3 id="availability-summary" className="text-base font-bold text-slate-800">Horas por técnico</h3>
                                <p className="text-sm text-slate-600">{point?.name} · {formatDate(query.from)} a {formatDate(query.to)}</p>
                            </div>
                            {technicians.length > 1 && <label className="w-full space-y-1 text-sm font-medium text-slate-700 sm:w-60">
                                <span>Técnico</span>
                                <select id="availability-technician" className={control} value={technicianFilter} onChange={event => setTechnicianFilter(event.target.value)}>
                                    <option value="">Todos los técnicos</option>
                                    {technicians.map(technician => <option key={technician.id} value={technician.id}>{technician.name}</option>)}
                                </select>
                            </label>}
                        </header>
                        {!isCurrentQuery && <p className="mb-3 text-sm text-amber-800">Pulsa Consultar para aplicar el punto y las fechas seleccionadas.</p>}
                        {point?.isActive === false && <p className="mb-3 text-sm text-slate-600">El punto está inactivo. Puedes consultar su historial.</p>}
                        {visibleTechnicians.length === 0 ? <p className="text-sm text-slate-600">Sin técnicos para el punto y período consultados.</p> : (
                            <div className="overflow-x-auto">
                                <table className="w-full whitespace-nowrap text-sm">
                                    <thead className="bg-slate-50 text-slate-600">
                                        <tr><th scope="col" className="px-3 py-2 text-left">Técnico</th><th scope="col" className="px-3 py-2 text-right">Programadas</th><th scope="col" className="px-3 py-2 text-right">Ausencias</th><th scope="col" className="px-3 py-2 text-right">Disponibles</th></tr>
                                    </thead>
                                    <tbody className="divide-y divide-slate-200">
                                        {visibleTechnicians.map(technician => (
                                            <tr key={technician.id}>
                                                <th scope="row" className="px-3 py-2 text-left font-medium text-slate-800">{technician.name}</th>
                                                <td className="px-3 py-2 text-right tabular-nums text-slate-700">{formatDuration(technician.scheduledMinutes)}</td>
                                                <td className="px-3 py-2 text-right tabular-nums text-slate-700">{formatDuration(technician.absenceMinutes)}</td>
                                                <td className="px-3 py-2 text-right font-semibold tabular-nums text-emerald-800">{formatDuration(technician.availableMinutes)}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        )}
                    </section>

                    <div className="grid gap-5 xl:grid-cols-2">
                        {(['shifts', 'absences'] as const).map(kind => {
                            const labels = periodLabels[kind];
                            const periods = data[kind]
                                .filter(period => !technicianFilter || String(period.technicianId) === technicianFilter)
                                .sort((first, second) => first.startsAt.localeCompare(second.startsAt));
                            return (
                                <section key={kind} aria-labelledby={`availability-${kind}`} className={panel}>
                                    <header className="mb-3 flex flex-wrap items-center justify-between gap-2">
                                        <h3 id={`availability-${kind}`} className="font-bold text-slate-800">{labels.heading}</h3>
                                        <button type="button" className={primary} disabled={!canWrite || !technicians.some(technician => technician.canSchedule !== false)} onClick={() => openEditor(kind)}>
                                            <Plus size={16} /> {labels.create}
                                        </button>
                                    </header>
                                    {periods.length === 0 ? <p className="text-sm text-slate-600">{labels.empty}</p> : (
                                        <ul className="max-h-96 divide-y divide-slate-200 overflow-y-auto">
                                            {periods.map(period => <li key={period.id} className="flex items-start justify-between gap-3 py-3">
                                                <div className="min-w-0">
                                                    <p className="break-words text-sm font-semibold text-slate-800">{technicianNames.get(period.technicianId) ?? `Técnico ${period.technicianId}`}</p>
                                                    <p className="text-sm text-slate-600"><time dateTime={period.startsAt}>{formatPeriodTime(period.startsAt)}</time> – <time dateTime={period.endsAt}>{formatPeriodTime(period.endsAt)}</time></p>
                                                    {period.category && <p className="mt-1 text-sm font-medium text-slate-700">{categories[period.category]}</p>}
                                                </div>
                                                <div className="flex shrink-0 gap-1">
                                                    <button type="button" className="rounded p-2 text-blue-700 hover:bg-blue-50 disabled:opacity-40" disabled={!canWrite} aria-label={`Editar ${labels.singular}`} title={`Editar ${labels.singular}`} onClick={() => openEditor(kind, period)}><Edit size={16} /></button>
                                                    <button type="button" className="rounded p-2 text-red-700 hover:bg-red-50 disabled:opacity-40" disabled={!canWrite} aria-label={`Anular ${labels.singular}`} title={`Anular ${labels.singular}`} onClick={() => void cancel(kind, period)}><Trash size={16} /></button>
                                                </div>
                                            </li>)}
                                        </ul>
                                    )}
                                </section>
                            );
                        })}
                    </div>
                </>
            )}

            {draft && <dialog ref={dialog} aria-labelledby="availability-editor-title" onCancel={event => { event.preventDefault(); if (!saving) setDraft(null); }} className="fixed inset-0 m-auto max-h-[calc(100vh_-_2rem)] w-[calc(100%_-_2rem)] max-w-lg overflow-y-auto rounded-xl p-0 text-slate-800 shadow-2xl backdrop:bg-slate-950/50">
                <form onSubmit={save} className="space-y-4 p-5">
                    <header>
                        <h3 id="availability-editor-title" className="text-lg font-bold">{draft.id ? `Editar ${periodLabels[draft.kind].singular}` : periodLabels[draft.kind].create}</h3>
                        <p className="text-sm text-slate-600">{point?.name} · Hora de Colombia</p>
                    </header>
                    <label className="block space-y-1 text-sm font-medium">
                        <span>Técnico</span>
                        <select id="availability-editor-technician" className={control} value={draft.technicianId} onChange={event => setDraft({ ...draft, technicianId: event.target.value })} disabled={Boolean(draft.id) || saving} required>
                            <option value="">Seleccionar técnico</option>
                            {draft.id ? <option value={draft.technicianId}>{technicianNames.get(Number(draft.technicianId)) ?? `Técnico ${draft.technicianId}`}</option> : technicians.filter(technician => technician.canSchedule !== false).map(technician => <option key={technician.id} value={technician.id}>{technician.name}</option>)}
                        </select>
                    </label>
                    <div className="grid gap-3 sm:grid-cols-2">
                        <label className="space-y-1 text-sm font-medium"><span>Inicio</span><input id="availability-starts-at" type="datetime-local" className={control} value={draft.startsAt} onChange={event => setDraft({ ...draft, startsAt: event.target.value })} required /></label>
                        <label className="space-y-1 text-sm font-medium"><span>Fin</span><input id="availability-ends-at" type="datetime-local" className={control} value={draft.endsAt} onChange={event => setDraft({ ...draft, endsAt: event.target.value })} required /></label>
                    </div>
                    {draft.kind === 'absences' && <label className="block space-y-1 text-sm font-medium">
                        <span>Categoría</span>
                        <select id="availability-category" className={control} value={draft.category} onChange={event => setDraft({ ...draft, category: event.target.value as Category | '' })} required>
                            <option value="">Seleccionar categoría</option>
                            {Object.entries(categories).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
                        </select>
                    </label>}
                    {draft.kind === 'shifts' && !draft.id && <label className="flex items-center gap-2 text-sm font-medium">
                        <input id="availability-repeat" type="checkbox" checked={draft.repeat} onChange={event => setDraft({ ...draft, repeat: event.target.checked })} /> Repetir por días de la semana
                    </label>}
                    {draft.kind === 'shifts' && !draft.id && <p className="text-sm text-slate-600">Para descontar un descanso, registra los bloques de trabajo por separado.</p>}
                    {draft.repeat && <fieldset className="space-y-3 rounded-lg border border-slate-200 px-3 pb-3">
                        <legend className="px-1 text-sm font-semibold">Días de inicio del turno</legend>
                        <div className="flex flex-wrap gap-x-3 gap-y-2">
                            {weekdayOrder.map(day => <label key={day} className="flex items-center gap-1 text-sm">
                                <input type="checkbox" value={day} checked={draft.daysOfWeek.includes(day)} onChange={event => setDraft({ ...draft, daysOfWeek: event.target.checked ? [...draft.daysOfWeek, day] : draft.daysOfWeek.filter(value => value !== day) })} /> {weekdays[day]}
                            </label>)}
                        </div>
                        <label className="block space-y-1 text-sm font-medium"><span>Repetir hasta</span><input id="availability-repeat-until" type="date" className={control} value={draft.repeatUntil} min={draft.startsAt.slice(0, 10)} onChange={event => setDraft({ ...draft, repeatUntil: event.target.value })} required /></label>
                    </fieldset>}
                    {draftError && <p role="alert" className="text-sm text-red-700">{draftError}</p>}
                    <div className="flex flex-wrap justify-end gap-2">
                        <button type="button" disabled={saving} className="rounded-lg px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-100 disabled:opacity-50" onClick={() => setDraft(null)}>Cancelar</button>
                        <button type="submit" className={primary} disabled={saving}>{saving ? 'Guardando…' : 'Guardar'}</button>
                    </div>
                </form>
            </dialog>}
        </div>
    );
};

export default TechnicianAvailability;
