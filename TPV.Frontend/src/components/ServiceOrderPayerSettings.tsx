import { useState } from 'react';
import type { FormEvent } from 'react';
import api from '../api/axios';
import { serviceOrderPayers, serviceOrderWorkTypes } from '../utils/serviceOrderPayers';
import type { ServiceOrderPayer, ServiceOrderPayerRule, ServiceOrderWorkType } from '../utils/serviceOrderPayers';

export function ServiceOrderPayerSettings({ onSave }: { onSave: (rule: ServiceOrderPayerRule) => void }) {
    const [rules, setRules] = useState<ServiceOrderPayerRule[]>([]);
    const [serviceType, setServiceType] = useState<ServiceOrderWorkType>('CORRECTIVO');
    const [workPayer, setWorkPayer] = useState<ServiceOrderPayer | ''>('');
    const [partPayer, setPartPayer] = useState<ServiceOrderPayer | ''>('');
    const [workAdds, setWorkAdds] = useState(false);
    const [partAdds, setPartAdds] = useState(false);
    const [loaded, setLoaded] = useState(false);
    const [loading, setLoading] = useState(false);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState('');
    const [saved, setSaved] = useState(false);

    const showRule = (type: ServiceOrderWorkType, source = rules) => {
        const rule = source.find(item => item.serviceType === type);
        setServiceType(type);
        setWorkPayer(rule?.workPayer ?? '');
        setPartPayer(rule?.partPayer ?? '');
        setWorkAdds(rule?.workAddsToCustomerTotal ?? false);
        setPartAdds(rule?.partAddsToCustomerTotal ?? false);
        setSaved(false);
        setError('');
    };

    const loadRules = async () => {
        if (loading || loaded) return;
        setLoading(true);
        setError('');
        try {
            const { data } = await api.get<ServiceOrderPayerRule[]>('/service-order-payer-rules');
            setRules(data);
            showRule(serviceType, data);
            setLoaded(true);
        } catch {
            setError('No se pudieron cargar las reglas de pagador.');
        } finally {
            setLoading(false);
        }
    };

    const saveRule = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (saving || !workPayer || !partPayer) return;
        setSaving(true);
        setError('');
        setSaved(false);
        try {
            const { data } = await api.put<ServiceOrderPayerRule>(`/service-order-payer-rules/${serviceType}`, {
                workPayer,
                workAddsToCustomerTotal: workPayer === 'CLIENTE' && workAdds,
                partPayer,
                partAddsToCustomerTotal: partPayer === 'CLIENTE' && partAdds
            });
            setRules(previous => [...previous.filter(rule => rule.serviceType !== data.serviceType), data]);
            onSave(data);
            setSaved(true);
        } catch {
            setError('No se pudo guardar la regla de pagador.');
        } finally {
            setSaving(false);
        }
    };

    const fieldClass = 'h-10 w-full rounded-md border border-slate-300 bg-white px-2 text-sm';

    return (
        <details className="rounded-lg border border-slate-200 bg-white p-4" onToggle={event => {
            if (event.currentTarget.open) void loadRules();
        }}>
            <summary className="cursor-pointer text-sm font-bold text-slate-900">Reglas de pagador</summary>
            {loading && <p className="mt-3 text-sm text-slate-600" role="status">Cargando reglas…</p>}
            {error && <p className="mt-3 text-sm text-red-700" role="alert">{error}</p>}
            {!loading && !loaded && error && (
                <button type="button" className="mt-2 text-sm font-semibold text-blue-700" onClick={() => void loadRules()}>Reintentar</button>
            )}
            {loaded && (
                <form onSubmit={saveRule} className="mt-4 space-y-3">
                    <fieldset disabled={saving} className="grid gap-3 sm:grid-cols-3">
                        <label className="space-y-1 text-sm font-medium text-slate-700">
                            <span>Tipo de servicio</span>
                            <select value={serviceType} onChange={event => showRule(event.target.value as ServiceOrderWorkType)} className={fieldClass}>
                                {serviceOrderWorkTypes.map(type => <option key={type.value} value={type.value}>{type.label}</option>)}
                            </select>
                        </label>
                        <div className="space-y-2">
                            <label className="block space-y-1 text-sm font-medium text-slate-700">
                                <span>Mano de obra</span>
                                <select required value={workPayer} className={fieldClass} onChange={event => {
                                    const value = event.target.value as ServiceOrderPayer | '';
                                    setWorkPayer(value);
                                    setWorkAdds(value === 'CLIENTE');
                                    setSaved(false);
                                }}>
                                    <option value="">Seleccione el pagador</option>
                                    {serviceOrderPayers.map(payer => <option key={payer.value} value={payer.value}>{payer.label}</option>)}
                                </select>
                            </label>
                            <label className="flex items-center gap-2 text-sm text-slate-700">
                                <input type="checkbox" checked={workAdds} disabled={workPayer !== 'CLIENTE'} onChange={event => {
                                    setWorkAdds(event.target.checked);
                                    setSaved(false);
                                }} /> Suma a la factura del cliente
                            </label>
                        </div>
                        <div className="space-y-2">
                            <label className="block space-y-1 text-sm font-medium text-slate-700">
                                <span>Repuestos e insumos</span>
                                <select required value={partPayer} className={fieldClass} onChange={event => {
                                    const value = event.target.value as ServiceOrderPayer | '';
                                    setPartPayer(value);
                                    setPartAdds(value === 'CLIENTE');
                                    setSaved(false);
                                }}>
                                    <option value="">Seleccione el pagador</option>
                                    {serviceOrderPayers.map(payer => <option key={payer.value} value={payer.value}>{payer.label}</option>)}
                                </select>
                            </label>
                            <label className="flex items-center gap-2 text-sm text-slate-700">
                                <input type="checkbox" checked={partAdds} disabled={partPayer !== 'CLIENTE'} onChange={event => {
                                    setPartAdds(event.target.checked);
                                    setSaved(false);
                                }} /> Suma a la factura del cliente
                            </label>
                        </div>
                    </fieldset>
                    <div className="flex items-center gap-3">
                        <button type="submit" disabled={saving || !workPayer || !partPayer} className="rounded-md bg-blue-700 px-4 py-2 text-sm font-semibold text-white disabled:opacity-60">
                            {saving ? 'Guardando…' : 'Guardar regla'}
                        </button>
                        {saved && <p className="text-sm font-medium text-emerald-700" role="status">Regla guardada.</p>}
                    </div>
                </form>
            )}
        </details>
    );
}
