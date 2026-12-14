import React, { useEffect, useState } from 'react';
import { isAxiosError } from 'axios';
import api from '../api/axios';
import { Edit, MapPin, Plus, Search, Trash, UserCheck, X } from 'lucide-react';
import { cities, departments } from '../utils/colombiaLocations';
import { useAuth } from '../context/AuthContext';

interface Branch {
    id: number;
    tenantId: number;
    tenantName?: string | null;
    name: string;
    address: string;
    phone: string;
    email: string;
    costCenter?: string | null;
    workshopType?: 'PROPIO' | 'TERCERIZADO' | null;
    isActive: boolean;
    managerName?: string;
    workshopManagerId?: number | null;
    workshopManagerName?: string;
    department?: string;
    city?: string;
    mainBrandId?: number | null;
    mainBrandName?: string;
    locations: InventoryLocation[];
}

interface WorkshopManager {
    id: number;
    name: string;
}
interface Brand { id: number; name: string; }
interface Company { id: number; name: string; }
interface InventoryLocation {
    id: number;
    code: string;
    name: string;
    isActive: boolean;
    isDefault: boolean;
}

const emptyForm = {
    tenantId: '',
    name: '',
    address: '',
    phone: '',
    email: '',
    costCenter: '',
    workshopType: '',
    isActive: true,
    workshopManagerId: '',
    mainBrandId: '',
    department: '',
    city: ''
};

const Branches = () => {
    const { user } = useAuth();
    const [branches, setBranches] = useState<Branch[]>([]);
    const [workshopManagers, setWorkshopManagers] = useState<WorkshopManager[]>([]);
    const [brands, setBrands] = useState<Brand[]>([]);
    const [companies, setCompanies] = useState<Company[]>([]);
    const [loading, setLoading] = useState(true);
    const [searchTerm, setSearchTerm] = useState('');
    const [isModalOpen, setIsModalOpen] = useState(false);
    const [currentBranch, setCurrentBranch] = useState<Branch | null>(null);
    const [formData, setFormData] = useState(emptyForm);

    useEffect(() => {
        fetchInitialData();
    }, []);

    const fetchInitialData = async () => {
        try {
            const tenantId = user?.tenantId;
            const companyRequest = tenantId == null
                ? api.get<Company[]>('/tenants').then(response => response.data)
                : api.get<Company>(`/tenants/${tenantId}`).then(response => [response.data]);
            const [branchesResponse, managersResponse, brandsResponse, companyOptions] = await Promise.all([
                api.get<Branch[]>('/branches/management'),
                api.get('/workshopmanagers'),
                api.get('/vehiclecatalogs/brands'),
                companyRequest.catch(() => [])
            ]);
            setBranches(branchesResponse.data);
            setWorkshopManagers(managersResponse.data);
            setBrands(brandsResponse.data);
            setCompanies(companyOptions);
        } catch (error) {
            console.error(error);
            alert('Error al cargar sucursales.');
        } finally {
            setLoading(false);
        }
    };

    const fetchBranches = async () => {
        const response = await api.get<Branch[]>('/branches/management');
        setBranches(response.data);
    };

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        const selectedManager = workshopManagers.find(m => m.id.toString() === formData.workshopManagerId);
        const payload = {
            tenantId: formData.tenantId ? Number(formData.tenantId) : null,
            name: formData.name,
            address: formData.address,
            phone: formData.phone,
            email: formData.email,
            costCenter: formData.costCenter,
            workshopType: formData.workshopType,
            isActive: formData.isActive,
            managerName: selectedManager?.name || (currentBranch?.workshopManagerId == null ? currentBranch?.managerName : '') || '',
            workshopManagerId: formData.workshopManagerId ? Number(formData.workshopManagerId) : null,
            mainBrandId: formData.mainBrandId ? Number(formData.mainBrandId) : null,
            department: formData.department,
            city: formData.city
        };

        try {
            if (currentBranch) {
                await api.put(`/branches/${currentBranch.id}`, payload);
            } else {
                await api.post('/branches', payload);
            }
            await fetchBranches();
            handleCloseModal();
        } catch (error) {
            const message = isAxiosError<{ message?: string }>(error) ? error.response?.data?.message : undefined;
            alert(message || 'Error al guardar la sucursal.');
        }
    };

    const handleOpenModal = (branch?: Branch) => {
        if (branch) {
            setCurrentBranch(branch);
            setFormData({
                name: branch.name,
                tenantId: branch.tenantId > 0 ? branch.tenantId.toString() : '',
                address: branch.address || '',
                phone: branch.phone || '',
                email: branch.email || '',
                costCenter: branch.costCenter || '',
                workshopType: branch.workshopType || '',
                isActive: branch.isActive,
                workshopManagerId: branch.workshopManagerId ? branch.workshopManagerId.toString() : '',
                mainBrandId: branch.mainBrandId ? branch.mainBrandId.toString() : '',
                department: branch.department || '',
                city: branch.city || ''
            });
        } else {
            setCurrentBranch(null);
            setFormData({ ...emptyForm, tenantId: user?.tenantId?.toString() ?? '' });
        }
        setIsModalOpen(true);
    };

    const handleCloseModal = () => {
        setIsModalOpen(false);
        setCurrentBranch(null);
    };

    const handleDelete = async (id: number) => {
        if (!window.confirm('Esta seguro de eliminar esta sucursal?')) return;

        try {
            await api.delete(`/branches/${id}`);
            await fetchBranches();
        } catch (error) {
            console.error(error);
            alert('No se puede eliminar la sucursal porque tiene registros asociados.');
        }
    };

    const filteredBranches = branches.filter(branch => {
        const search = searchTerm.toLowerCase();
        const managerName = branch.workshopManagerName || branch.managerName || '';

        return branch.name.toLowerCase().includes(search) ||
            (branch.address || '').toLowerCase().includes(search) ||
            (branch.phone || '').includes(searchTerm) ||
            (branch.email || '').toLowerCase().includes(search) ||
            (branch.tenantName || '').toLowerCase().includes(search) ||
            (branch.costCenter || '').toLowerCase().includes(search) ||
            managerName.toLowerCase().includes(search) ||
            (branch.city || '').toLowerCase().includes(search) ||
            (branch.department || '').toLowerCase().includes(search);
    });

    const selectedCompanyName = currentBranch?.tenantName || companies.find(company => company.id.toString() === formData.tenantId)?.name;
    const selectedDepartment = departments.find(department => department.name === formData.department || department.id === formData.department);
    const municipalityOptions = cities.filter(city => city.departmentId === selectedDepartment?.id);

    if (loading) return <div>Cargando...</div>;

    return (
        <div className="space-y-6">
            <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                <h2 className="flex items-center text-2xl font-bold text-slate-800">
                    <MapPin className="mr-2" /> Sucursales
                </h2>
                <button
                    onClick={() => handleOpenModal()}
                    className="inline-flex items-center justify-center rounded-lg bg-blue-600 px-4 py-2 text-white shadow-lg shadow-blue-500/30 transition-all hover:bg-blue-700"
                >
                    <Plus size={20} className="mr-1" /> Nueva Sucursal
                </button>
            </div>

            <div className="relative">
                <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-400" size={20} />
                <input
                    type="text"
                    placeholder="Buscar por nombre, empresa, centro de costo o ciudad..."
                    className="w-full rounded-xl border border-slate-200 py-2 pl-10 pr-4 transition-all focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-500/20"
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                />
            </div>

            <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
                {filteredBranches.map((branch) => {
                    const managerName = branch.workshopManagerName || branch.managerName;

                    return (
                        <div key={branch.id} className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm transition-shadow hover:shadow-md">
                            <div className="mb-4 flex items-start justify-between gap-3">
                                <div className="min-w-0">
                                    <h3 className="truncate text-lg font-bold text-slate-800">{branch.name}</h3>
                                    <span className={`mt-1 inline-block rounded px-2 py-0.5 text-xs font-medium ${branch.isActive ? 'bg-emerald-50 text-emerald-800' : 'bg-slate-100 text-slate-700'}`}>
                                        {branch.isActive ? 'Activa' : 'Inactiva'}
                                    </span>
                                    <div className="mt-1 flex items-start text-sm text-slate-500">
                                        <MapPin size={14} className="mr-1 mt-0.5 shrink-0" />
                                        <span>
                                            {branch.address}
                                            {branch.city && (
                                                <>
                                                    <br />
                                                    {branch.city}{branch.department ? `, ${branch.department}` : ''}
                                                </>
                                            )}
                                        </span>
                                    </div>
                                </div>
                                <div className="flex shrink-0 space-x-2">
                                    <button
                                        onClick={() => handleOpenModal(branch)}
                                        className="rounded-lg p-2 text-blue-600 transition-colors hover:bg-blue-50"
                                        title="Editar"
                                    >
                                        <Edit size={18} />
                                    </button>
                                    <button
                                        onClick={() => handleDelete(branch.id)}
                                        className="rounded-lg p-2 text-red-600 transition-colors hover:bg-red-50"
                                        title="Eliminar"
                                    >
                                        <Trash size={18} />
                                    </button>
                                </div>
                            </div>
                            <div className="space-y-2 text-sm text-slate-600">
                                <dl className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-3 gap-y-2">
                                    <dt className="font-medium">Empresa</dt>
                                    <dd className="break-words">{branch.tenantName || (branch.tenantId > 0 ? `Empresa ${branch.tenantId}` : 'Sin empresa registrada')}</dd>
                                    <dt className="font-medium">Centro de costo</dt>
                                    <dd className="break-words">{branch.costCenter || 'Sin especificar'}</dd>
                                    <dt className="font-medium">Tipo de taller</dt>
                                    <dd>{branch.workshopType === 'PROPIO' ? 'Propio' : branch.workshopType === 'TERCERIZADO' ? 'Tercerizado' : 'Sin especificar'}</dd>
                                </dl>
                                <div className="flex items-center">
                                    <span className="w-24 font-medium">MARCA:</span>
                                    <span className="min-w-0 truncate">{branch.mainBrandName || 'SIN ASIGNAR'}</span>
                                </div>
                                {branch.phone && (
                                    <div className="flex items-center">
                                        <span className="w-24 font-medium">Telefono:</span>
                                        <span className="min-w-0 truncate">{branch.phone}</span>
                                    </div>
                                )}
                                {branch.email && (
                                    <div className="flex items-center">
                                        <span className="w-24 font-medium">Email:</span>
                                        <span className="min-w-0 truncate">{branch.email}</span>
                                    </div>
                                )}
                                <div className="flex items-center">
                                    <UserCheck size={16} className="mr-2 text-slate-400" />
                                    <span className="min-w-0 truncate">{managerName || 'Sin jefe de taller asignado'}</span>
                                </div>
                            </div>
                            <details className="mt-4 border-t border-slate-200 pt-3 text-sm text-slate-600">
                                <summary className="cursor-pointer font-medium text-slate-700">
                                    Ubicaciones de bodega ({branch.locations.length})
                                </summary>
                                {branch.locations.length > 0 ? (
                                    <ul className="mt-2 space-y-2">
                                        {branch.locations.map(location => (
                                            <li key={location.id} className="break-words">
                                                <span className="font-medium">{location.code}</span> {location.name}
                                                {location.isDefault && <span className="ml-2 text-xs text-slate-500">Predeterminada</span>}
                                                {!location.isActive && <span className="ml-2 text-xs text-slate-500">Inactiva</span>}
                                            </li>
                                        ))}
                                    </ul>
                                ) : <p className="mt-2">Sin ubicaciones de bodega registradas.</p>}
                            </details>
                        </div>
                    );
                })}
            </div>

            {isModalOpen && (
                <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4">
                    <div className="max-h-[calc(100vh-2rem)] w-full max-w-md overflow-y-auto rounded-xl bg-white shadow-2xl">
                        <div className="flex items-center justify-between border-b border-slate-100 p-6">
                            <h3 className="text-xl font-bold text-slate-800">
                                {currentBranch ? 'Editar Sucursal' : 'Nueva Sucursal'}
                            </h3>
                            <button onClick={handleCloseModal} className="text-slate-400 hover:text-slate-600">
                                <X size={24} />
                            </button>
                        </div>
                        <form onSubmit={handleSubmit} className="space-y-4 p-6">
                            <div>
                                <label htmlFor="branch-company" className="mb-1 block text-sm font-medium text-slate-700">Empresa</label>
                                {currentBranch || user?.tenantId != null ? (
                                    <input
                                        id="branch-company"
                                        className="w-full rounded-lg border-slate-300 bg-slate-50 text-slate-600"
                                        value={selectedCompanyName || (formData.tenantId ? `Empresa ${formData.tenantId}` : 'Sin empresa registrada')}
                                        readOnly
                                    />
                                ) : (
                                    <select
                                        id="branch-company"
                                        required
                                        className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500"
                                        value={formData.tenantId}
                                        onChange={(e) => setFormData({ ...formData, tenantId: e.target.value, workshopManagerId: '', mainBrandId: '' })}
                                    >
                                        <option value="">Seleccionar empresa...</option>
                                        {companies.map(company => <option key={company.id} value={company.id}>{company.name}</option>)}
                                    </select>
                                )}
                            </div>
                            <div>
                                <label className="mb-1 block text-sm font-medium text-slate-700">Nombre</label>
                                <input
                                    type="text"
                                    required
                                    className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500"
                                    value={formData.name}
                                    onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                                />
                            </div>

                            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                                <div>
                                    <label htmlFor="branch-cost-center" className="mb-1 block text-sm font-medium text-slate-700">Centro de costo</label>
                                    <input
                                        id="branch-cost-center"
                                        type="text"
                                        maxLength={80}
                                        className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500"
                                        value={formData.costCenter}
                                        onChange={(e) => setFormData({ ...formData, costCenter: e.target.value })}
                                    />
                                </div>
                                <div>
                                    <label htmlFor="branch-workshop-type" className="mb-1 block text-sm font-medium text-slate-700">Tipo de taller</label>
                                    <select id="branch-workshop-type" className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500" value={formData.workshopType} onChange={(e) => setFormData({ ...formData, workshopType: e.target.value })}>
                                        <option value="">Sin especificar</option>
                                        <option value="PROPIO">Propio</option>
                                        <option value="TERCERIZADO">Tercerizado</option>
                                    </select>
                                </div>
                            </div>

                            <div>
                                <label htmlFor="branch-status" className="mb-1 block text-sm font-medium text-slate-700">Estado</label>
                                <select id="branch-status" className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500" value={formData.isActive ? 'active' : 'inactive'} onChange={(e) => setFormData({ ...formData, isActive: e.target.value === 'active' })}>
                                    <option value="active">Activa</option>
                                    <option value="inactive">Inactiva</option>
                                </select>
                            </div>

                            <div>
                                <label className="mb-1 block text-sm font-medium text-slate-700">Jefe de Taller</label>
                                <select
                                    className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500"
                                    value={formData.workshopManagerId}
                                    onChange={(e) => setFormData({ ...formData, workshopManagerId: e.target.value })}
                                >
                                    <option value="">Sin asignar</option>
                                    {currentBranch?.workshopManagerId && !workshopManagers.some(manager => manager.id === currentBranch.workshopManagerId) && (
                                        <option value={currentBranch.workshopManagerId}>{currentBranch.workshopManagerName || currentBranch.managerName || 'Jefe registrado'}</option>
                                    )}
                                    {workshopManagers.map((manager) => (
                                        <option key={manager.id} value={manager.id}>
                                            {manager.name}
                                        </option>
                                    ))}
                                </select>
                            </div>

                            <div>
                                <label className="mb-1 block text-sm font-medium text-slate-700">MARCA PRINCIPAL</label>
                                <select className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500" value={formData.mainBrandId} onChange={(e) => setFormData({ ...formData, mainBrandId: e.target.value })}>
                                    <option value="">SIN ASIGNAR</option>
                                    {currentBranch?.mainBrandId && !brands.some(brand => brand.id === currentBranch.mainBrandId) && (
                                        <option value={currentBranch.mainBrandId}>{currentBranch.mainBrandName || 'Marca registrada'}</option>
                                    )}
                                    {brands.map(brand => <option key={brand.id} value={brand.id}>{brand.name}</option>)}
                                </select>
                            </div>

                            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                                <div>
                                    <label className="mb-1 block text-sm font-medium text-slate-700">Departamento</label>
                                    <select
                                        className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500"
                                        value={formData.department}
                                        onChange={(e) => setFormData({ ...formData, department: e.target.value, city: '' })}
                                    >
                                        <option value="">Seleccionar...</option>
                                        {formData.department && !departments.some(dept => dept.name === formData.department) && (
                                            <option value={formData.department}>{selectedDepartment?.name || formData.department}</option>
                                        )}
                                        {departments.map((dept) => (
                                            <option key={dept.id} value={dept.name}>
                                                {dept.name}
                                            </option>
                                        ))}
                                    </select>
                                </div>
                                <div>
                                    <label className="mb-1 block text-sm font-medium text-slate-700">Ciudad</label>
                                    <select
                                        className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500"
                                        value={formData.city}
                                        onChange={(e) => setFormData({ ...formData, city: e.target.value })}
                                        disabled={!formData.department}
                                    >
                                        <option value="">Seleccionar...</option>
                                        {formData.city && !municipalityOptions.some(city => city.name === formData.city) && (
                                            <option value={formData.city}>{municipalityOptions.find(city => city.id === formData.city)?.name || formData.city}</option>
                                        )}
                                        {municipalityOptions.map((city) => (
                                            <option key={city.id} value={city.name}>
                                                {city.name}
                                            </option>
                                        ))}
                                    </select>
                                </div>
                            </div>

                            <div>
                                <label className="mb-1 block text-sm font-medium text-slate-700">Direccion</label>
                                <input
                                    type="text"
                                    className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500"
                                    value={formData.address}
                                    onChange={(e) => setFormData({ ...formData, address: e.target.value })}
                                />
                            </div>
                            <div>
                                <label className="mb-1 block text-sm font-medium text-slate-700">Telefono</label>
                                <input
                                    type="text"
                                    className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500"
                                    value={formData.phone}
                                    onChange={(e) => setFormData({ ...formData, phone: e.target.value })}
                                />
                            </div>
                            <div>
                                <label className="mb-1 block text-sm font-medium text-slate-700">Email</label>
                                <input
                                    type="email"
                                    className="w-full rounded-lg border-slate-300 focus:border-blue-500 focus:ring-1 focus:ring-blue-500"
                                    value={formData.email}
                                    onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                                />
                            </div>
                            <div className="flex justify-end space-x-3 pt-4">
                                <button
                                    type="button"
                                    onClick={handleCloseModal}
                                    className="rounded-lg px-4 py-2 text-slate-700 transition-colors hover:bg-slate-100"
                                >
                                    Cancelar
                                </button>
                                <button
                                    type="submit"
                                    className="rounded-lg bg-blue-600 px-4 py-2 text-white shadow-lg shadow-blue-500/30 transition-colors hover:bg-blue-700"
                                >
                                    Guardar
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
};

export default Branches;
