import { useEffect, useMemo, useState } from 'react';
import { Edit2, Plus, Save, Trash2, X } from 'lucide-react';
import api from '../api/axios';

type Brand = { id: number; code: string; name: string; isActive: boolean };
type FuelSystem = 'CARBURADOR' | 'INYECCION';
type VehicleModel = {
    id: number;
    brandId: number;
    brandName: string;
    code: string;
    name: string;
    isActive: boolean;
    modelYear?: number | null;
    displacementCc?: number | null;
    fuelSystem?: FuelSystem | null;
    alias?: string | null;
};

const emptyModelForm = {
    id: 0, brandId: 0, code: '', name: '', modelYear: '', displacementCc: '', fuelSystem: '' as FuelSystem | '', alias: ''
};
const fuelLabels: Record<FuelSystem, string> = { CARBURADOR: 'Carburador', INYECCION: 'Inyección' };
const displacementFormat = new Intl.NumberFormat('es-CO', { maximumFractionDigits: 2 });
const searchText = (value: string) => value.toLocaleLowerCase('es-CO').normalize('NFD').replace(/\p{M}/gu, '');

const inputClass = 'w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100';
const labelClass = 'mb-1 block text-xs font-semibold uppercase text-slate-600';

export default function VehicleCatalogs() {
    const [brands, setBrands] = useState<Brand[]>([]);
    const [models, setModels] = useState<VehicleModel[]>([]);
    const [brandForm, setBrandForm] = useState({ id: 0, code: '', name: '' });
    const [modelForm, setModelForm] = useState(emptyModelForm);
    const [modelSearch, setModelSearch] = useState('');
    const [error, setError] = useState('');

    const load = async () => {
        const [brandResponse, modelResponse] = await Promise.all([
            api.get<Brand[]>('/vehiclecatalogs/brands', { params: { includeInactive: true } }),
            api.get<VehicleModel[]>('/vehiclecatalogs/models', { params: { includeInactive: true } })
        ]);
        setBrands(brandResponse.data);
        setModels(modelResponse.data);
    };

    useEffect(() => { load().catch(() => setError('No fue posible cargar los catálogos.')); }, []);
    const activeBrands = useMemo(() => brands.filter(b => b.isActive), [brands]);
    const visibleModels = useMemo(() => {
        const term = searchText(modelSearch.trim());
        return models.filter(model => [model.brandName, model.code, model.name, model.alias ?? '']
            .some(value => searchText(value).includes(term)));
    }, [models, modelSearch]);

    const saveBrand = async (event: React.FormEvent) => {
        event.preventDefault(); setError('');
        try {
            const payload = { code: brandForm.code.trim().toUpperCase(), name: brandForm.name.trim() };
            brandForm.id ? await api.put(`/vehiclecatalogs/brands/${brandForm.id}`, payload) : await api.post('/vehiclecatalogs/brands', payload);
            setBrandForm({ id: 0, code: '', name: '' }); await load();
        } catch (e: any) { setError(e.response?.data?.message || 'No fue posible guardar la marca.'); }
    };

    const saveModel = async (event: React.FormEvent) => {
        event.preventDefault(); setError('');
        try {
            const payload = {
                brandId: modelForm.brandId,
                code: modelForm.code.trim().toUpperCase(),
                name: modelForm.name.trim(),
                specifications: {
                    modelYear: modelForm.modelYear === '' ? null : Number(modelForm.modelYear),
                    displacementCc: modelForm.displacementCc === '' ? null : Number(modelForm.displacementCc),
                    fuelSystem: modelForm.fuelSystem || null,
                    alias: modelForm.alias.trim() || null
                }
            };
            modelForm.id ? await api.put(`/vehiclecatalogs/models/${modelForm.id}`, payload) : await api.post('/vehiclecatalogs/models', payload);
            setModelForm(emptyModelForm); await load();
        } catch (e: any) { setError(e.response?.data?.message || 'No fue posible guardar el modelo.'); }
    };

    const deactivate = async (kind: 'brands' | 'models', id: number) => {
        if (!window.confirm('¿Desea desactivar este registro?')) return;
        try { await api.delete(`/vehiclecatalogs/${kind}/${id}`); await load(); }
        catch (e: any) { setError(e.response?.data?.message || 'No fue posible desactivar el registro.'); }
    };

    return <div className="space-y-8 p-4 md:p-6">
        <div><h1 className="text-2xl font-bold text-slate-900">MARCAS Y MODELOS</h1><p className="text-sm text-slate-500">CATÁLOGO FORMAL POR EMPRESA</p></div>
        {error && <div className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</div>}
        <section className="space-y-4">
            <h2 className="text-lg font-bold text-slate-800">MARCAS</h2>
            <form onSubmit={saveBrand} className="grid gap-3 border-y border-slate-200 py-4 md:grid-cols-[180px_1fr_auto] md:items-end">
                <label><span className={labelClass}>CÓDIGO</span><input required maxLength={30} className={inputClass} value={brandForm.code} onChange={e => setBrandForm({ ...brandForm, code: e.target.value })} /></label>
                <label><span className={labelClass}>NOMBRE</span><input required maxLength={100} className={inputClass} value={brandForm.name} onChange={e => setBrandForm({ ...brandForm, name: e.target.value })} /></label>
                <div className="flex gap-2"><button title="Guardar marca" className="inline-flex h-10 items-center gap-2 rounded-md bg-blue-600 px-4 text-sm font-semibold text-white"><Save size={17} /> GUARDAR</button>{brandForm.id > 0 && <button type="button" title="Cancelar edición" onClick={() => setBrandForm({ id: 0, code: '', name: '' })} className="h-10 rounded-md border border-slate-300 px-3"><X size={17} /></button>}</div>
            </form>
            <div className="overflow-x-auto"><table className="w-full text-left text-sm"><thead className="bg-slate-100 text-xs uppercase text-slate-600"><tr><th className="p-3">CÓDIGO</th><th className="p-3">NOMBRE</th><th className="p-3">ESTADO</th><th className="w-24 p-3">ACCIONES</th></tr></thead><tbody>{brands.map(b => <tr key={b.id} className="border-b border-slate-200"><td className="p-3 font-mono">{b.code}</td><td className="p-3 font-medium">{b.name}</td><td className="p-3">{b.isActive ? 'ACTIVA' : 'INACTIVA'}</td><td className="p-3"><div className="flex gap-2"><button title="Editar marca" onClick={() => setBrandForm({ id: b.id, code: b.code, name: b.name })}><Edit2 size={17} /></button>{b.isActive && <button title="Desactivar marca" onClick={() => deactivate('brands', b.id)} className="text-red-600"><Trash2 size={17} /></button>}</div></td></tr>)}</tbody></table></div>
        </section>
        <section className="space-y-4">
            <h2 className="text-lg font-bold text-slate-800">MODELOS</h2>
            <form onSubmit={saveModel} className="grid gap-3 border-y border-slate-200 py-4 sm:grid-cols-2 lg:grid-cols-4 lg:items-end">
                <label><span className={labelClass}>MARCA</span><select required className={inputClass} value={modelForm.brandId || ''} onChange={e => setModelForm({ ...modelForm, brandId: Number(e.target.value) })}><option value="">SELECCIONE</option>{activeBrands.map(b => <option key={b.id} value={b.id}>{b.name}</option>)}</select></label>
                <label><span className={labelClass}>CÓDIGO</span><input required maxLength={30} className={inputClass} value={modelForm.code} onChange={e => setModelForm({ ...modelForm, code: e.target.value })} /></label>
                <label><span className={labelClass}>NOMBRE</span><input required maxLength={100} className={inputClass} value={modelForm.name} onChange={e => setModelForm({ ...modelForm, name: e.target.value })} /></label>
                <label><span className={labelClass}>ALIAS</span><input maxLength={100} className={inputClass} value={modelForm.alias} onChange={e => setModelForm({ ...modelForm, alias: e.target.value })} /></label>
                <label><span className={labelClass}>AÑO MODELO</span><input type="number" min="1900" max="2100" step="1" className={inputClass} value={modelForm.modelYear} onChange={e => setModelForm({ ...modelForm, modelYear: e.target.value })} /></label>
                <label><span className={labelClass}>CILINDRAJE (CC)</span><input type="number" min="0.01" max="9999999.99" step="0.01" className={inputClass} value={modelForm.displacementCc} onChange={e => setModelForm({ ...modelForm, displacementCc: e.target.value })} /></label>
                <label>
                    <span className={labelClass}>ALIMENTACIÓN</span>
                    <select className={inputClass} value={modelForm.fuelSystem} onChange={e => setModelForm({ ...modelForm, fuelSystem: e.target.value as FuelSystem | '' })}>
                        <option value="">Sin especificar</option>
                        <option value="CARBURADOR">Carburador</option>
                        <option value="INYECCION">Inyección</option>
                    </select>
                </label>
                <div className="flex gap-2"><button title="Guardar modelo" className="inline-flex h-10 items-center gap-2 rounded-md bg-blue-600 px-4 text-sm font-semibold text-white"><Plus size={17} /> GUARDAR</button>{modelForm.id > 0 && <button type="button" title="Cancelar edición" onClick={() => setModelForm(emptyModelForm)} className="h-10 rounded-md border border-slate-300 px-3"><X size={17} /></button>}</div>
            </form>
            <label className="block max-w-sm">
                <span className={labelClass}>Buscar modelos</span>
                <input type="search" placeholder="Marca, código, nombre o alias" className={inputClass} value={modelSearch} onChange={e => setModelSearch(e.target.value)} />
            </label>
            <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                    <thead className="bg-slate-100 text-xs uppercase text-slate-600">
                        <tr>
                            <th className="p-3">Marca</th><th className="p-3">Código</th><th className="p-3">Modelo</th>
                            <th className="p-3">Alias</th><th className="p-3">Año modelo</th><th className="p-3">Cilindraje (cc)</th>
                            <th className="p-3">Alimentación</th><th className="p-3">Estado</th><th className="w-24 p-3">Acciones</th>
                        </tr>
                    </thead>
                    <tbody>
                        {visibleModels.map(model => (
                            <tr key={model.id} className="border-b border-slate-200">
                                <td className="p-3">{model.brandName}</td>
                                <td className="p-3 font-mono">{model.code}</td>
                                <td className="p-3 font-medium">{model.name}</td>
                                <td className="p-3">{model.alias ?? '—'}</td>
                                <td className="p-3">{model.modelYear ?? '—'}</td>
                                <td className="p-3">{model.displacementCc == null ? '—' : displacementFormat.format(model.displacementCc)}</td>
                                <td className="p-3">{model.fuelSystem ? fuelLabels[model.fuelSystem] : '—'}</td>
                                <td className="p-3">{model.isActive ? 'ACTIVO' : 'INACTIVO'}</td>
                                <td className="p-3">
                                    <div className="flex gap-2">
                                        <button title="Editar modelo" onClick={() => setModelForm({
                                            id: model.id, brandId: model.brandId, code: model.code, name: model.name,
                                            modelYear: model.modelYear?.toString() ?? '', displacementCc: model.displacementCc?.toString() ?? '',
                                            fuelSystem: model.fuelSystem ?? '', alias: model.alias ?? ''
                                        })}><Edit2 size={17} /></button>
                                        {model.isActive && <button title="Desactivar modelo" onClick={() => deactivate('models', model.id)} className="text-red-600"><Trash2 size={17} /></button>}
                                    </div>
                                </td>
                            </tr>
                        ))}
                        {visibleModels.length === 0 && <tr><td colSpan={9} className="p-4 text-center text-slate-500">No hay modelos para mostrar.</td></tr>}
                    </tbody>
                </table>
            </div>
        </section>
    </div>;
}
