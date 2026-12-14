import { useEffect, useMemo, useRef, useState } from 'react';
import {
    Car,
    Check,
    CheckCircle2,
    ClipboardList,
    FileText,
    Plus,
    RefreshCw,
    Search,
    Stethoscope,
    Trash2,
    Wrench,
    XCircle
} from 'lucide-react';
import Swal from 'sweetalert2';
import api from '../api/axios';
import { ServiceOrderPayerSettings } from '../components/ServiceOrderPayerSettings';
import { ServiceOrderWorkTable } from '../components/ServiceOrderWorkTable';
import type { ServiceOrderWork, WorkStatusAction } from '../components/ServiceOrderWorkTable';
import { useAuth } from '../context/AuthContext';
import { serviceOrderPayers, serviceOrderWorkTypes } from '../utils/serviceOrderPayers';
import type { ServiceOrderPayer, ServiceOrderPayerRule, ServiceOrderWorkType } from '../utils/serviceOrderPayers';
import VehicleIntake from './VehicleIntake';

type WorkspaceTab = 'intake' | 'diagnosis' | 'works' | 'parts' | 'closure';

interface StatusHistory {
    id: number;
    status: string;
    changedAt: string;
    changedByName?: string;
    notes?: string;
}

interface ServiceOrder {
    id: number;
    branchId?: number;
    orderNumber: string;
    customerName: string;
    plate: string;
    brand: string;
    model: string;
    year: number;
    mileage: number;
    chassisNumber?: string;
    intakeDateTime: string;
    promisedDeliveryDateTime?: string;
    exitDateTime?: string;
    status: string;
    workshopManager?: string;
    receivedByName?: string;
    fuelLevel?: string;
    initialObservations?: string;
    visualCondition?: string;
    visualEvidenceImages?: string[];
    intakeCustomerSignatureDataUrl?: string;
    problemDescription?: string;
    technicalDiagnosis?: string;
    customerApprovedDiagnosis?: boolean | null;
    diagnosisApprovalDate?: string;
    diagnosedAt?: string;
    diagnosedByName?: string;
    technician?: string;
    technicianId?: number | null;
    deliveryNotes?: string;
    statusHistory?: StatusHistory[];
}

interface ServiceOrderPart {
    id: number;
    productId: number;
    productName: string;
    sku: string;
    quantity: number;
    unitCode: string;
    lineType: string;
    payer: string;
    addsToCustomerTotal: boolean;
    unitPrice: number;
    discountAmount: number;
    subTotal: number;
}

interface Invoice {
    saleId: number;
    invoiceNumber: string;
    date: string;
    totalAmount: number;
    paymentMethod: string;
}

interface ServiceOrderWorkspaceData {
    order: ServiceOrder;
    works: ServiceOrderWork[];
    availableTechnicians?: Array<{ id: number; name: string }>;
    parts: ServiceOrderPart[];
    payerRules?: ServiceOrderPayerRule[];
    invoice?: Invoice | null;
    billableLaborTotal: number;
    billableLaborTaxTotal: number;
    billablePartsTotal: number;
    estimatedCustomerTotal: number;
    hasDiagnosis: boolean;
    allWorksCompleted: boolean;
    canEdit: boolean;
    canClose: boolean;
    canInvoice: boolean;
}

interface MotorcycleService {
    id: number;
    name: string;
    description?: string;
    estimatedMinutes?: number;
    price: number;
    taxRate: number;
}

interface ProductSearchResult {
    id: number;
    name: string;
    sku: string;
    price: number;
    stockQuantity: number;
}

interface DraftPart extends ProductSearchResult {
    draftId: number;
    quantity: number;
    lineType: 'REPUESTO' | 'INSUMO';
    payer: ServiceOrderPayer;
    serviceType: ServiceOrderWorkType;
    reviewMileage: string;
}

const tabs: Array<{ id: WorkspaceTab; label: string; icon: typeof Car }> = [
    { id: 'intake', label: 'Ingreso', icon: Car },
    { id: 'diagnosis', label: 'Diagnóstico', icon: Stethoscope },
    { id: 'works', label: 'Trabajos y repuestos', icon: Wrench },
    { id: 'closure', label: 'Cierre y factura', icon: CheckCircle2 }
];

const money = (value: number) => new Intl.NumberFormat('es-CO', {
    style: 'currency',
    currency: 'COP',
    maximumFractionDigits: 0
}).format(value || 0);

const localDateTime = () => {
    const date = new Date();
    date.setMinutes(date.getMinutes() - date.getTimezoneOffset());
    return date.toISOString().slice(0, 16);
};

const errorMessage = (error: unknown, fallback: string) => {
    if (typeof error === 'object' && error !== null && 'response' in error) {
        const response = (error as { response?: { data?: unknown } }).response;
        const data = response?.data;
        if (typeof data === 'string' && data.trim()) return data;
        if (typeof data === 'object' && data !== null && 'message' in data) {
            const message = (data as { message?: unknown }).message;
            if (typeof message === 'string' && message.trim()) return message;
        }
    }
    return fallback;
};

const ServiceOrders = () => {
    const { user } = useAuth();
    const [orders, setOrders] = useState<ServiceOrder[]>([]);
    const [search, setSearch] = useState('');
    const [loadingOrders, setLoadingOrders] = useState(false);
    const [workspace, setWorkspace] = useState<ServiceOrderWorkspaceData | null>(null);
    const [loadingWorkspace, setLoadingWorkspace] = useState(false);
    const [creating, setCreating] = useState(false);
    const [activeTab, setActiveTab] = useState<WorkspaceTab>('intake');
    const requestedOrderId = useRef<number | null>(null);
    const workspaceRequest = useRef<AbortController | null>(null);

    const [problemDescription, setProblemDescription] = useState('');
    const [technicalDiagnosis, setTechnicalDiagnosis] = useState('');
    const [customerApproval, setCustomerApproval] = useState('PENDIENTE');
    const [approvalDate, setApprovalDate] = useState('');
    const [savingDiagnosis, setSavingDiagnosis] = useState(false);
    const [savingWorkStatus, setSavingWorkStatus] = useState(false);

    const [serviceCatalog, setServiceCatalog] = useState<MotorcycleService[]>([]);
    const [serviceSearch, setServiceSearch] = useState('');
    const [selectedServiceId, setSelectedServiceId] = useState<number | null>(null);
    const [serviceOptionsOpen, setServiceOptionsOpen] = useState(false);
    const [serviceCatalogError, setServiceCatalogError] = useState('');
    const [workEstimatedHours, setWorkEstimatedHours] = useState('');
    const [workTechnicianId, setWorkTechnicianId] = useState('');
    const [workReviewMileage, setWorkReviewMileage] = useState('');
    const [workCost, setWorkCost] = useState('');
    const [workTaxRate, setWorkTaxRate] = useState('0');
    const [workPayer, setWorkPayer] = useState<ServiceOrderPayer>('CLIENTE');
    const [workAddsToTotal, setWorkAddsToTotal] = useState(true);
    const [workType, setWorkType] = useState<ServiceOrderWorkType>('CORRECTIVO');
    const [savingWork, setSavingWork] = useState(false);

    const [productSearch, setProductSearch] = useState('');
    const [productResults, setProductResults] = useState<ProductSearchResult[]>([]);
    const [draftParts, setDraftParts] = useState<DraftPart[]>([]);
    const partDraftId = useRef(0);
    const [savingParts, setSavingParts] = useState(false);

    const [allServicesCompleted, setAllServicesCompleted] = useState(false);
    const [materialsProcessed, setMaterialsProcessed] = useState(false);
    const [noPendingTechnicalNotes, setNoPendingTechnicalNotes] = useState(false);
    const [deliveryNotes, setDeliveryNotes] = useState('');
    const [exitDateTime, setExitDateTime] = useState(localDateTime);
    const [customerSignatureName, setCustomerSignatureName] = useState('');
    const [paymentMethod, setPaymentMethod] = useState('Cash');
    const [savingClosure, setSavingClosure] = useState(false);
    const [generatingInvoice, setGeneratingInvoice] = useState(false);

    const payerRules = workspace?.payerRules;
    const workPayerRule = payerRules?.find(rule => rule.serviceType === workType);
    const workHasMileage = workType === 'PREVENTIVO' || workType === 'REVISION_PLAN';

    const resetWorkDraft = () => {
        setSelectedServiceId(null);
        setServiceSearch('');
        setServiceOptionsOpen(false);
        setWorkEstimatedHours('');
        setWorkTechnicianId('');
        setWorkCost('');
        setWorkTaxRate('0');
        setWorkReviewMileage('');
        setWorkPayer('CLIENTE');
        setWorkAddsToTotal(true);
        setWorkType('CORRECTIVO');
    };

    const resetOrderDraft = () => {
        resetWorkDraft();
        setProductSearch('');
        setProductResults([]);
        setDraftParts([]);
        setAllServicesCompleted(false);
        setMaterialsProcessed(false);
        setNoPendingTechnicalNotes(false);
        setDeliveryNotes('');
        setExitDateTime(localDateTime());
        setCustomerSignatureName('');
        setPaymentMethod('Cash');
    };

    const loadOrders = async (term = search) => {
        setLoadingOrders(true);
        try {
            const response = await api.get(`/ServiceOrders?search=${encodeURIComponent(term.trim())}`);
            setOrders(response.data || []);
        } catch (error) {
            await Swal.fire('No se pudieron cargar las órdenes', errorMessage(error, 'Intenta nuevamente.'), 'error');
        } finally {
            setLoadingOrders(false);
        }
    };

    const loadWorkspace = async (orderId: number, nextTab?: WorkspaceTab) => {
        workspaceRequest.current?.abort();
        const request = new AbortController();
        workspaceRequest.current = request;
        if (requestedOrderId.current !== orderId) {
            requestedOrderId.current = orderId;
            resetOrderDraft();
            setWorkspace(null);
        }
        setLoadingWorkspace(true);
        setCreating(false);
        try {
            const response = await api.get(`/ServiceOrders/${orderId}/workspace`, { signal: request.signal });
            if (request.signal.aborted) return;
            const data = response.data as ServiceOrderWorkspaceData;
            setWorkspace(data);
            setOrders(previous => previous.map(order => order.id === data.order.id ? data.order : order));
            setProblemDescription(data.order.problemDescription || '');
            setTechnicalDiagnosis(data.order.technicalDiagnosis || '');
            setCustomerApproval(data.order.customerApprovedDiagnosis === true
                ? 'APROBADO'
                : data.order.customerApprovedDiagnosis === false ? 'NO_APROBADO' : 'PENDIENTE');
            setApprovalDate(data.order.diagnosisApprovalDate?.slice(0, 10) || '');
            if (nextTab) setActiveTab(nextTab);
        } catch (error) {
            if (!request.signal.aborted) {
                await Swal.fire('No se pudo abrir la orden', errorMessage(error, 'La orden ya no está disponible.'), 'error');
            }
        } finally {
            if (workspaceRequest.current === request) setLoadingWorkspace(false);
        }
    };

    const refreshWorkspace = async (orderId: number, nextTab?: WorkspaceTab) => {
        if (requestedOrderId.current === orderId) await loadWorkspace(orderId, nextTab);
    };

    useEffect(() => () => workspaceRequest.current?.abort(), []);

    useEffect(() => {
        api.get('/MotorcycleServices')
            .then(response => {
                setServiceCatalog(response.data || []);
                setServiceCatalogError('');
            })
            .catch(() => {
                setServiceCatalog([]);
                setServiceCatalogError('No se pudo cargar el catálogo de servicios.');
            });
    }, []);

    useEffect(() => {
        const timer = window.setTimeout(() => loadOrders(search), 250);
        return () => window.clearTimeout(timer);
    }, [search]);

    useEffect(() => {
        const clean = productSearch.trim();
        if (clean.length < 2) {
            setProductResults([]);
            return;
        }
        const request = new AbortController();
        const timer = window.setTimeout(async () => {
            try {
                const response = await api.get('/sales/products', {
                    params: { search: clean, branchId: workspace?.order.branchId },
                    signal: request.signal
                });
                if (!request.signal.aborted) setProductResults(response.data || []);
            } catch {
                if (!request.signal.aborted) setProductResults([]);
            }
        }, 250);
        return () => {
            window.clearTimeout(timer);
            request.abort();
        };
    }, [productSearch, workspace?.order.branchId]);

    const filteredServices = useMemo(() => {
        const term = serviceSearch.trim().toLocaleLowerCase();
        return serviceCatalog
            .filter(service => selectedServiceId !== null || !term || `${service.name} ${service.description || ''}`.toLocaleLowerCase().includes(term))
            .slice(0, 8);
    }, [selectedServiceId, serviceCatalog, serviceSearch]);

    const selectService = (service: MotorcycleService) => {
        setSelectedServiceId(service.id);
        setServiceSearch(service.name);
        setServiceOptionsOpen(false);
        setWorkEstimatedHours(service.estimatedMinutes ? (service.estimatedMinutes / 60).toFixed(2) : '');
        setWorkCost(service.price.toString());
        setWorkTaxRate(service.taxRate.toString());
    };

    const saveDiagnosis = async (event: React.FormEvent) => {
        event.preventDefault();
        if (!workspace) return;
        setSavingDiagnosis(true);
        try {
            await api.put(`/ServiceOrders/${workspace.order.id}/diagnosis`, {
                problemDescription,
                technicalDiagnosis,
                customerApproved: customerApproval === 'PENDIENTE' ? null : customerApproval === 'APROBADO',
                approvalDate: approvalDate ? new Date(`${approvalDate}T12:00:00`).toISOString() : null
            });
            await refreshWorkspace(workspace.order.id, 'diagnosis');
            await loadOrders();
            await Swal.fire('Diagnóstico guardado', 'La orden quedó actualizada.', 'success');
        } catch (error) {
            await Swal.fire('No se pudo guardar', errorMessage(error, 'Revisa los datos del diagnóstico.'), 'error');
        } finally {
            setSavingDiagnosis(false);
        }
    };

    const saveWork = async (event: React.FormEvent) => {
        event.preventDefault();
        if (!workspace) return;
        const selectedService = serviceCatalog.find(service => service.id === selectedServiceId);
        if (!selectedService || selectedService.name !== serviceSearch) {
            setServiceOptionsOpen(true);
            await Swal.fire('Selecciona un servicio', 'El trabajo debe corresponder a un servicio activo del catálogo.', 'warning');
            return;
        }
        if (!workTechnicianId && !workspace.order.technician?.trim()) {
            await Swal.fire('Orden sin técnico', 'Esta orden debe tener un técnico asignado desde el ingreso del vehículo.', 'warning');
            return;
        }
        setSavingWork(true);
        try {
            await api.post(`/ServiceOrders/${workspace.order.id}/works`, {
                productId: null,
                description: serviceSearch,
                technicianId: workTechnicianId ? Number(workTechnicianId) : null,
                estimatedTimeHours: workEstimatedHours ? Number(workEstimatedHours) : null,
                actualTimeHours: null,
                laborCost: workCost ? Number(workCost) : 0,
                taxRate: workTaxRate ? Number(workTaxRate) : 0,
                payer: workPayerRule?.workPayer ?? workPayer,
                addsToCustomerTotal: workPayerRule?.workAddsToCustomerTotal ?? (workPayer === 'CLIENTE' && workAddsToTotal),
                serviceType: workType,
                maintenanceReviewMileage: workHasMileage && workReviewMileage ? Number(workReviewMileage) : null,
                status: 'PENDIENTE'
            });
            if (requestedOrderId.current === workspace.order.id) resetWorkDraft();
            await refreshWorkspace(workspace.order.id, 'works');
        } catch (error) {
            await Swal.fire('No se pudo agregar el trabajo', errorMessage(error, 'Revisa los datos ingresados.'), 'error');
        } finally {
            setSavingWork(false);
        }
    };

    const advanceWork = async (work: ServiceOrderWork, nextStatus: WorkStatusAction) => {
        if (!workspace?.canEdit || savingWorkStatus) return;
        try {
            setSavingWorkStatus(true);
            let actualTimeHours: number | null = null;
            let pauseReason: string | null = null;
            let technicianId: number | null = null;
            if (nextStatus === 'EN_PROCESO' && work.measuredSeconds == null) {
                const eligible = workspace.availableTechnicians ?? [];
                if (!eligible.some(technician => technician.id === work.technicianId)) {
                    if (eligible.length === 0) {
                        await Swal.fire('Sin técnicos disponibles', 'Asigna un técnico activo a este punto antes de iniciar.', 'warning');
                        return;
                    }
                    const result = await Swal.fire({
                        title: 'Técnico que ejecutará el trabajo',
                        input: 'select',
                        inputOptions: Object.fromEntries(eligible.map(technician => [technician.id, technician.name])),
                        inputPlaceholder: 'Selecciona un técnico',
                        showCancelButton: true,
                        confirmButtonText: 'Iniciar',
                        cancelButtonText: 'Cancelar',
                        inputValidator: value => value ? undefined : 'Selecciona un técnico de este punto.',
                    });
                    if (!result.isConfirmed) return;
                    technicianId = Number(result.value);
                }
            }
            if (nextStatus === 'EN_PAUSA') {
                const result = await Swal.fire({
                    title: 'Pausar trabajo',
                    input: 'textarea',
                    inputLabel: 'Motivo de la pausa',
                    inputAttributes: { maxlength: '300' },
                    showCancelButton: true,
                    confirmButtonText: 'Pausar',
                    cancelButtonText: 'Cancelar',
                    inputValidator: value => value.trim() ? undefined : 'Indica el motivo de la pausa.',
                });
                if (!result.isConfirmed) return;
                pauseReason = String(result.value).trim();
            }
            if (nextStatus === 'REALIZADO' && work.measuredSeconds == null) {
                const result = await Swal.fire({
                    title: 'Finalizar trabajo',
                    input: 'number',
                    inputLabel: 'Tiempo real en horas',
                    inputValue: work.actualTimeHours || '',
                    inputAttributes: { min: '0.01', step: '0.01' },
                    showCancelButton: true,
                    confirmButtonText: 'Marcar realizado',
                    cancelButtonText: 'Cancelar',
                    inputValidator: value => {
                        const hours = Number(value);
                        if (!Number.isFinite(hours) || hours < 0.01) return 'Registra un tiempo de al menos 0,01 horas.';
                        if (Number(hours.toFixed(2)) !== hours) return 'Usa hasta dos decimales para el tiempo real.';
                    }
                });
                if (!result.isConfirmed) return;
                actualTimeHours = Number(result.value);
            }
            await api.put(`/ServiceOrders/${workspace.order.id}/works/${work.id}/status`, {
                status: nextStatus,
                expectedStatus: work.status,
                expectedLastSessionId: work.sessions?.reduce((latest, session) => Math.max(latest, session.id), 0) ?? 0,
                actualTimeHours,
                pauseReason,
                technicianId,
            });
            await refreshWorkspace(workspace.order.id, 'works');
        } catch (error) {
            await Swal.fire('No se pudo actualizar', errorMessage(error, 'Intenta nuevamente.'), 'error');
            await refreshWorkspace(workspace.order.id, 'works');
        } finally {
            setSavingWorkStatus(false);
        }
    };

    const addDraftPart = (product: ProductSearchResult) => {
        if (product.stockQuantity <= 0) {
            Swal.fire('Sin existencia', 'El artículo no tiene disponibilidad en esta sucursal.', 'warning');
            return;
        }
        const draftId = ++partDraftId.current;
        setDraftParts(previous => {
            const existing = previous.find(item => item.id === product.id && item.serviceType === 'CORRECTIVO'
                && item.payer === 'CLIENTE' && item.lineType === 'REPUESTO');
            if (existing) {
                return previous.map(item => item.draftId === existing.draftId
                    ? { ...item, quantity: Math.min(item.quantity + 1, item.stockQuantity) }
                    : item);
            }
            return [...previous, {
                ...product,
                draftId,
                quantity: 1,
                lineType: 'REPUESTO',
                payer: 'CLIENTE',
                serviceType: 'CORRECTIVO',
                reviewMileage: ''
            }];
        });
        setProductSearch('');
        setProductResults([]);
    };

    const updateDraftPart = (draftId: number, fields: Partial<DraftPart>) => {
        setDraftParts(previous => previous.map(item => item.draftId === draftId ? { ...item, ...fields } : item));
    };

    const confirmParts = async () => {
        if (!workspace || draftParts.length === 0) return;
        if (draftParts.some(item => (item.serviceType === 'PREVENTIVO' || item.reviewMileage)
            && (!Number.isInteger(Number(item.reviewMileage)) || Number(item.reviewMileage) <= 0))) {
            await Swal.fire('Indica la revisión', 'Registra el kilometraje de la revisión en cada repuesto o insumo que la requiera.', 'warning');
            return;
        }
        setSavingParts(true);
        try {
            await api.post(`/ServiceOrders/${workspace.order.id}/parts/confirm`, {
                items: draftParts.map(item => {
                    const rule = payerRules?.find(rule => rule.serviceType === item.serviceType);
                    return {
                        productId: item.id,
                        quantity: item.quantity,
                        unitOfMeasureId: null,
                        discountType: 'NONE',
                        discountValue: 0,
                        lineType: item.lineType,
                        payer: rule?.partPayer ?? item.payer,
                        addsToCustomerTotal: rule?.partAddsToCustomerTotal ?? item.payer === 'CLIENTE',
                        serviceType: item.serviceType,
                        maintenanceReviewMileage: item.reviewMileage ? Number(item.reviewMileage) : null,
                        technician: null,
                        estimatedTimeHours: null,
                        actualTimeHours: null
                    };
                })
            });
            if (requestedOrderId.current === workspace.order.id) setDraftParts([]);
            await refreshWorkspace(workspace.order.id, 'works');
            await Swal.fire('Consumo registrado', 'Los artículos se descontaron del inventario y quedaron ligados a la orden.', 'success');
        } catch (error) {
            await Swal.fire('No se pudo registrar el consumo', errorMessage(error, 'Revisa cantidades y existencias.'), 'error');
        } finally {
            setSavingParts(false);
        }
    };

    const closeOrder = async () => {
        if (!workspace) return;
        setSavingClosure(true);
        try {
            await api.put(`/ServiceOrders/${workspace.order.id}/close`, {
                allServicesCompleted,
                materialsProcessed,
                noPendingTechnicalNotes,
                deliveryNotes,
                exitDateTime: exitDateTime || null,
                closeType: 'NORMAL',
                closeReason: null,
                customerSignatureName,
                specialCloseSupervisorName: null
            });
            await refreshWorkspace(workspace.order.id, 'closure');
            await loadOrders();
            await Swal.fire({ title: 'Orden finalizada', icon: 'success' });
        } catch (error) {
            await Swal.fire('No se pudo finalizar', errorMessage(error, 'Verifica el diagnóstico, los trabajos y el checklist.'), 'error');
        } finally {
            setSavingClosure(false);
        }
    };

    const generateInvoice = async () => {
        if (!workspace) return;
        setGeneratingInvoice(true);
        try {
            const response = await api.post(`/ServiceOrders/${workspace.order.id}/invoice`, {
                laborCost: workspace.billableLaborTotal,
                paymentMethod
            });
            await refreshWorkspace(workspace.order.id, 'closure');
            await loadOrders();
            await Swal.fire('Factura generada', `Documento ${response.data.invoiceNumber}`, 'success');
        } catch (error) {
            await Swal.fire('No se pudo facturar', errorMessage(error, 'Revisa el estado de la orden.'), 'error');
        } finally {
            setGeneratingInvoice(false);
        }
    };

    const cancelOrder = async () => {
        if (!workspace) return;
        const result = await Swal.fire({
            title: 'Anular orden',
            input: 'textarea',
            inputLabel: 'Motivo obligatorio',
            showCancelButton: true,
            confirmButtonText: 'Anular orden',
            cancelButtonText: 'Volver',
            confirmButtonColor: '#dc2626',
            inputValidator: value => value?.trim() ? undefined : 'Indica el motivo de anulación.'
        });
        if (!result.isConfirmed) return;
        try {
            await api.put(`/ServiceOrders/${workspace.order.id}/cancel`, { reason: result.value.trim() });
            await refreshWorkspace(workspace.order.id, activeTab);
            await loadOrders();
        } catch (error) {
            await Swal.fire('No se pudo anular', errorMessage(error, 'Intenta nuevamente.'), 'error');
        }
    };

    const statusClass = (status: string) => {
        if (status === 'CERRADA') return 'bg-emerald-100 text-emerald-800';
        if (status === 'FINALIZADA') return 'bg-cyan-100 text-cyan-800';
        if (status === 'CANCELADA' || status === 'ANULADA') return 'bg-red-100 text-red-800';
        return 'bg-blue-100 text-blue-800';
    };

    return (
        <div className="space-y-4">
            <header className="flex flex-col gap-3 border-b border-slate-200 pb-4 sm:flex-row sm:items-center sm:justify-between">
                <div>
                    <p className="text-xs font-bold uppercase text-slate-500">Órdenes de servicio</p>
                    <h1 className="text-2xl font-extrabold text-slate-950">Expediente de taller</h1>
                    <p className="mt-1 text-sm text-slate-600">Ingreso, diagnóstico, ejecución, consumos, cierre y factura en un solo lugar.</p>
                </div>
                <button
                    type="button"
                    onClick={() => {
                        requestedOrderId.current = null;
                        workspaceRequest.current?.abort();
                        resetOrderDraft();
                        setCreating(true);
                        setWorkspace(null);
                        setActiveTab('intake');
                    }}
                    className="inline-flex h-11 items-center justify-center gap-2 rounded-lg bg-blue-600 px-4 text-sm font-bold text-white shadow-sm hover:bg-blue-700"
                >
                    <Plus size={18} /> Nuevo ingreso
                </button>
            </header>

            {user?.roles?.includes('Admin') && (
                <ServiceOrderPayerSettings onSave={rule => setWorkspace(current => current && {
                    ...current,
                    payerRules: [...(current.payerRules ?? []).filter(item => item.serviceType !== rule.serviceType), rule]
                })} />
            )}

            {creating ? (
                <section className="rounded-lg border border-slate-200 bg-white p-4 shadow-sm sm:p-6">
                    <div className="mb-5 flex items-center justify-between border-b border-slate-200 pb-4">
                        <div>
                            <h2 className="text-lg font-extrabold text-slate-950">Registrar vehículo</h2>
                            <p className="text-sm text-slate-500">Al guardar, el expediente quedará abierto en esta misma pantalla.</p>
                        </div>
                        <button type="button" onClick={() => setCreating(false)} className="rounded-lg border border-slate-300 px-3 py-2 text-sm font-bold text-slate-700 hover:bg-slate-50">Cancelar</button>
                    </div>
                    <VehicleIntake
                        embedded
                        onOrderCreated={order => {
                            loadOrders('');
                            loadWorkspace(order.id, 'intake');
                        }}
                    />
                </section>
            ) : (
                <div className="grid min-h-[680px] gap-4 xl:grid-cols-[300px_minmax(0,1fr)]">
                    <aside className="self-start rounded-lg border border-slate-200 bg-white shadow-sm xl:sticky xl:top-20">
                        <div className="border-b border-slate-200 p-4">
                            <label className="text-xs font-bold uppercase text-slate-500">Buscar orden</label>
                            <div className="mt-2 flex gap-2">
                                <div className="relative min-w-0 flex-1">
                                    <Search size={17} className="absolute left-3 top-3 text-slate-400" />
                                    <input
                                        value={search}
                                        onChange={event => setSearch(event.target.value)}
                                        onKeyDown={event => { if (event.key === 'Enter') loadOrders(); }}
                                        placeholder="Orden, placa o cliente"
                                        className="h-11 w-full rounded-lg border border-slate-300 pl-9 pr-3 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100"
                                    />
                                </div>
                                <button type="button" onClick={() => loadOrders()} title="Buscar" className="flex h-11 w-11 items-center justify-center rounded-lg border border-slate-300 text-slate-700 hover:bg-slate-50">
                                    {loadingOrders ? <RefreshCw size={17} className="animate-spin" /> : <Search size={17} />}
                                </button>
                            </div>
                        </div>
                        <div className="max-h-[520px] overflow-y-auto p-2 xl:max-h-[calc(100vh-250px)]">
                            {orders.map(order => (
                                <button
                                    key={order.id}
                                    type="button"
                                    onClick={() => loadWorkspace(order.id)}
                                    className={`mb-1 w-full rounded-md border px-3 py-3 text-left transition ${workspace?.order.id === order.id ? 'border-blue-300 bg-blue-50' : 'border-transparent hover:bg-slate-50'}`}
                                >
                                    <div className="flex items-start justify-between gap-2">
                                        <span className="text-sm font-extrabold text-slate-900">{order.orderNumber || `OS-${order.id}`}</span>
                                        <span className={`rounded px-1.5 py-0.5 text-[10px] font-bold ${statusClass(order.status)}`}>{order.status}</span>
                                    </div>
                                    <div className="mt-1 text-sm font-semibold text-slate-700">{order.plate} · {order.customerName}</div>
                                    <div className="mt-1 text-xs text-slate-500">{new Date(order.intakeDateTime).toLocaleString()}</div>
                                </button>
                            ))}
                            {!loadingOrders && orders.length === 0 && <p className="px-3 py-8 text-center text-sm text-slate-500">No hay órdenes para mostrar.</p>}
                        </div>
                    </aside>

                    <main className="min-w-0">
                        {loadingWorkspace ? (
                            <div className="flex min-h-96 items-center justify-center rounded-lg border border-slate-200 bg-white text-slate-500"><RefreshCw className="mr-2 animate-spin" size={18} /> Cargando expediente...</div>
                        ) : !workspace ? (
                            <div className="flex min-h-96 flex-col items-center justify-center rounded-lg border border-dashed border-slate-300 bg-white px-6 text-center">
                                <ClipboardList size={42} className="text-slate-300" />
                                <h2 className="mt-4 text-lg font-extrabold text-slate-900">Selecciona una orden</h2>
                                <p className="mt-1 max-w-md text-sm text-slate-500">Abre un expediente existente o registra un nuevo ingreso para continuar todo el proceso de taller.</p>
                            </div>
                        ) : (
                            <div className="overflow-hidden rounded-lg border border-slate-200 bg-white shadow-sm">
                                <div className="border-b border-slate-200 px-4 py-4 sm:px-6">
                                    <div className="flex flex-col gap-4 lg:flex-row lg:items-start lg:justify-between">
                                        <div>
                                            <div className="flex flex-wrap items-center gap-2">
                                                <h2 className="text-xl font-extrabold text-slate-950">{workspace.order.orderNumber || `OS-${workspace.order.id}`}</h2>
                                                <span className={`rounded-md px-2 py-1 text-xs font-bold ${statusClass(workspace.order.status)}`}>{workspace.order.status}</span>
                                            </div>
                                            <p className="mt-1 text-sm font-semibold text-slate-700">{workspace.order.plate} · {workspace.order.brand} {workspace.order.model} · {workspace.order.customerName}</p>
                                            <p className="mt-1 text-xs text-slate-500">Ingreso {new Date(workspace.order.intakeDateTime).toLocaleString()} · {workspace.order.mileage.toLocaleString()} km</p>
                                        </div>
                                        <div className="grid grid-cols-3 gap-3 text-right">
                                            <div><div className="text-[10px] font-bold uppercase text-slate-500">Trabajos</div><div className="text-sm font-extrabold text-slate-900">{money(workspace.billableLaborTotal)}</div><div className="text-[10px] font-semibold text-slate-500">IVA {money(workspace.billableLaborTaxTotal)}</div></div>
                                            <div><div className="text-[10px] font-bold uppercase text-slate-500">Repuestos</div><div className="text-sm font-extrabold text-slate-900">{money(workspace.billablePartsTotal)}</div></div>
                                            <div><div className="text-[10px] font-bold uppercase text-slate-500">Estimado</div><div className="text-sm font-extrabold text-blue-700">{money(workspace.estimatedCustomerTotal)}</div></div>
                                        </div>
                                    </div>
                                </div>

                                <nav className="overflow-x-auto border-b border-slate-200 bg-slate-50" aria-label="Etapas de la orden">
                                    <div className="flex min-w-max px-2">
                                        {tabs.map(tab => {
                                            const Icon = tab.icon;
                                            const complete = tab.id === 'intake'
                                                || (tab.id === 'diagnosis' && workspace.hasDiagnosis)
                                                || (tab.id === 'works' && workspace.works.length > 0 && workspace.allWorksCompleted)
                                                || (tab.id === 'parts' && workspace.parts.length > 0)
                                                || (tab.id === 'closure' && workspace.order.status === 'CERRADA');
                                            return (
                                                <button
                                                    key={tab.id}
                                                    type="button"
                                                    onClick={() => setActiveTab(tab.id)}
                                                    className={`relative flex h-14 items-center gap-2 px-4 text-sm font-bold ${activeTab === tab.id ? 'text-blue-700' : 'text-slate-600 hover:text-slate-900'}`}
                                                >
                                                    <Icon size={17} /> {tab.label}
                                                    {complete && <Check size={14} className="text-emerald-600" />}
                                                    {activeTab === tab.id && <span className="absolute inset-x-3 bottom-0 h-0.5 bg-blue-600" />}
                                                </button>
                                            );
                                        })}
                                    </div>
                                </nav>

                                <div className="p-4 sm:p-6">
                                    {activeTab === 'intake' && (
                                        <div className="space-y-6">
                                            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                                                {[
                                                    ['Fecha y hora de ingreso', new Date(workspace.order.intakeDateTime).toLocaleString()],
                                                    ['Cliente', workspace.order.customerName],
                                                    ['Vehículo', `${workspace.order.brand} ${workspace.order.model} ${workspace.order.year}`],
                                                    ['Chasis / VIN', workspace.order.chassisNumber || 'Sin registrar'],
                                                    ['Técnico asignado', workspace.order.technician || 'Sin asignar'],
                                                    ['Jefe de taller', workspace.order.workshopManager || 'Sin asignar'],
                                                    ['Combustible', workspace.order.fuelLevel || 'Sin registrar'],
                                                    ['Recibido por usuario', workspace.order.receivedByName || 'Sin registrar'],
                                                    ['Entrega prometida', workspace.order.promisedDeliveryDateTime ? new Date(workspace.order.promisedDeliveryDateTime).toLocaleString() : 'Sin definir'],
                                                    ['Firma de ingreso', workspace.order.intakeCustomerSignatureDataUrl ? 'Capturada' : 'No capturada']
                                                ].map(([label, value]) => (
                                                    <div key={label} className="border-b border-slate-200 pb-3">
                                                        <div className="text-xs font-bold uppercase text-slate-500">{label}</div>
                                                        <div className="mt-1 text-sm font-semibold text-slate-900">{value}</div>
                                                    </div>
                                                ))}
                                            </div>
                                            <div className="grid gap-5 lg:grid-cols-2">
                                                <div>
                                                    <h3 className="text-sm font-extrabold text-slate-900">Observaciones iniciales</h3>
                                                    <p className="mt-2 whitespace-pre-wrap text-sm text-slate-600">{workspace.order.initialObservations || 'Sin observaciones.'}</p>
                                                </div>
                                                <div>
                                                    <h3 className="text-sm font-extrabold text-slate-900">Estado visual</h3>
                                                    <p className="mt-2 whitespace-pre-wrap text-sm text-slate-600">{workspace.order.visualCondition || 'Sin novedades registradas.'}</p>
                                                </div>
                                            </div>
                                            {(workspace.order.visualEvidenceImages || []).length > 0 && (
                                                <div>
                                                    <h3 className="mb-3 text-sm font-extrabold text-slate-900">Evidencias fotográficas</h3>
                                                    <div className="grid grid-cols-2 gap-3 md:grid-cols-3 xl:grid-cols-4">
                                                        {(workspace.order.visualEvidenceImages || []).map((image, index) => (
                                                            <a key={index} href={image} target="_blank" rel="noreferrer" className="block aspect-[4/3] overflow-hidden rounded-md border border-slate-200 bg-slate-50">
                                                                <img src={image} alt={`Evidencia ${index + 1}`} className="h-full w-full object-contain" />
                                                            </a>
                                                        ))}
                                                    </div>
                                                </div>
                                            )}
                                        </div>
                                    )}

                                    {activeTab === 'diagnosis' && (
                                        <form onSubmit={saveDiagnosis} className="space-y-5">
                                            <div className="flex items-start justify-between gap-3">
                                                <div><h3 className="text-lg font-extrabold text-slate-950">Diagnóstico</h3><p className="text-sm text-slate-500">Registra lo informado por el cliente y la conclusión técnica.</p></div>
                                                {workspace.order.diagnosedByName && <span className="text-xs text-slate-500">Último registro: {workspace.order.diagnosedByName}</span>}
                                            </div>
                                            <fieldset disabled={!workspace.canEdit} className="space-y-5 disabled:opacity-70">
                                                <div className="grid gap-4 lg:grid-cols-2">
                                                    <label className="space-y-1"><span className="text-xs font-bold uppercase text-slate-600">Problema reportado</span><textarea required value={problemDescription} onChange={event => setProblemDescription(event.target.value)} className="min-h-32 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" /></label>
                                                    <label className="space-y-1"><span className="text-xs font-bold uppercase text-slate-600">Diagnóstico técnico</span><textarea required value={technicalDiagnosis} onChange={event => setTechnicalDiagnosis(event.target.value)} className="min-h-32 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:border-blue-500 focus:ring-2 focus:ring-blue-100" /></label>
                                                </div>
                                                <div className="grid gap-4 sm:grid-cols-2">
                                                    <label className="space-y-1"><span className="text-xs font-bold uppercase text-slate-600">Aprobación del cliente</span><select value={customerApproval} onChange={event => setCustomerApproval(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm"><option value="PENDIENTE">Pendiente</option><option value="APROBADO">Aprobado</option><option value="NO_APROBADO">No aprobado</option></select></label>
                                                    <label className="space-y-1"><span className="text-xs font-bold uppercase text-slate-600">Fecha de aprobación</span><input type="date" value={approvalDate} onChange={event => setApprovalDate(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm" /></label>
                                                </div>
                                                <div className="flex justify-end"><button disabled={savingDiagnosis} className="h-11 rounded-lg bg-blue-600 px-5 text-sm font-bold text-white hover:bg-blue-700 disabled:opacity-60">{savingDiagnosis ? 'Guardando...' : 'Guardar diagnóstico'}</button></div>
                                            </fieldset>
                                        </form>
                                    )}

                                    {activeTab === 'works' && (
                                        <div className="space-y-6">
                                            <form onSubmit={saveWork} className="space-y-4 border-b border-slate-200 pb-6">
                                                <div><h3 className="text-lg font-extrabold text-slate-950">Trabajos y servicios</h3><p className="text-sm text-slate-500">Selecciona el servicio, asigna técnico, tiempo y valor.</p></div>
                                                <fieldset disabled={!workspace.canEdit} className="grid gap-3 lg:grid-cols-12 disabled:opacity-70">
                                                    <div className="relative space-y-1 lg:col-span-4">
                                                        <label htmlFor="service-order-work-service" className="block text-xs font-bold uppercase text-slate-600">Servicio del catálogo</label>
                                                        <div className="relative">
                                                            <input
                                                                id="service-order-work-service"
                                                                required
                                                                autoComplete="off"
                                                                value={serviceSearch}
                                                                onFocus={() => setServiceOptionsOpen(true)}
                                                                onBlur={() => window.setTimeout(() => setServiceOptionsOpen(false), 150)}
                                                                onChange={event => {
                                                                    setServiceSearch(event.target.value);
                                                                    setSelectedServiceId(null);
                                                                    setServiceOptionsOpen(true);
                                                                }}
                                                                onKeyDown={event => {
                                                                    if (event.key === 'Escape') setServiceOptionsOpen(false);
                                                                    if (event.key === 'Enter' && serviceOptionsOpen && filteredServices.length > 0) {
                                                                        event.preventDefault();
                                                                        selectService(filteredServices[0]);
                                                                    }
                                                                }}
                                                                placeholder="Buscar y seleccionar servicio..."
                                                                className={`h-11 w-full rounded-lg border px-3 pr-10 text-sm outline-none focus:ring-2 ${selectedServiceId ? 'border-emerald-400 focus:border-emerald-500 focus:ring-emerald-100' : 'border-slate-300 focus:border-blue-500 focus:ring-blue-100'}`}
                                                            />
                                                            {selectedServiceId && <Check size={18} className="pointer-events-none absolute right-3 top-1/2 -translate-y-1/2 text-emerald-600" />}
                                                        </div>
                                                        {serviceCatalogError && <span className="block text-xs font-semibold text-red-600">{serviceCatalogError}</span>}
                                                        {serviceOptionsOpen && (
                                                            <div className="absolute z-30 mt-1 max-h-64 w-full overflow-y-auto rounded-md border border-slate-200 bg-white p-1 shadow-xl">
                                                                {filteredServices.map(service => (
                                                                    <button
                                                                        type="button"
                                                                        key={service.id}
                                                                        onMouseDown={event => event.preventDefault()}
                                                                        onClick={() => selectService(service)}
                                                                        className="flex w-full items-start justify-between gap-3 rounded px-3 py-2 text-left text-sm hover:bg-blue-50 focus:bg-blue-50 focus:outline-none"
                                                                    >
                                                                        <span className="min-w-0">
                                                                            <span className="block font-semibold text-slate-900">{service.name}</span>
                                                                            {service.description && <span className="mt-0.5 block truncate text-xs text-slate-500">{service.description}</span>}
                                                                        </span>
                                                                        <span className="shrink-0 text-right text-xs font-semibold text-slate-500">
                                                                            {service.estimatedMinutes ? <span className="block">{service.estimatedMinutes} min</span> : null}
                                                                            <span className="block text-blue-700">{money(service.price)} + IVA {service.taxRate}%</span>
                                                                        </span>
                                                                    </button>
                                                                ))}
                                                                {filteredServices.length === 0 && (
                                                                    <div className="px-3 py-4 text-center text-sm text-slate-500">
                                                                        {serviceCatalogError || 'No hay servicios del catálogo que coincidan.'}
                                                                    </div>
                                                                )}
                                                            </div>
                                                        )}
                                                    </div>
                                                    <label className="space-y-1 lg:col-span-3">
                                                        <span className="text-xs font-bold uppercase text-slate-600">Técnico del trabajo</span>
                                                        <select value={workTechnicianId} onChange={event => setWorkTechnicianId(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm">
                                                            <option value="">{workspace.order.technician ? `${workspace.order.technician} (ingreso)` : 'Seleccione un técnico'}</option>
                                                            {workspace.availableTechnicians?.filter(technician => technician.id !== workspace.order.technicianId).map(technician => (
                                                                <option key={technician.id} value={technician.id}>{technician.name}</option>
                                                            ))}
                                                        </select>
                                                    </label>
                                                    <label className="space-y-1 lg:col-span-2"><span className="text-xs font-bold uppercase text-slate-600">Tiempo estimado</span><input type="number" min="0" step="0.01" value={workEstimatedHours} onChange={event => setWorkEstimatedHours(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm" /></label>
                                                    <label className="space-y-1 lg:col-span-2"><span className="text-xs font-bold uppercase text-slate-600">Precio fijo</span><input type="number" min="0" value={workCost} readOnly className="h-11 w-full rounded-lg border border-slate-300 bg-slate-50 px-3 text-sm font-semibold" /></label>
                                                    <label className="space-y-1 lg:col-span-1"><span className="text-xs font-bold uppercase text-slate-600">IVA %</span><input type="number" value={workTaxRate} readOnly className="h-11 w-full rounded-lg border border-slate-300 bg-slate-50 px-3 text-sm font-semibold" /></label>
                                                    <label className="space-y-1 lg:col-span-3">
                                                        <span className="text-xs font-bold uppercase text-slate-600">Tipo de servicio</span>
                                                        <select value={workType} onChange={event => setWorkType(event.target.value as ServiceOrderWorkType)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm">
                                                            {serviceOrderWorkTypes.map(type => <option key={type.value} value={type.value}>{type.label}</option>)}
                                                        </select>
                                                    </label>
                                                    <label className="space-y-1 lg:col-span-2">
                                                        <span className="text-xs font-bold uppercase text-slate-600">Pagador{workPayerRule ? ' según regla' : ''}</span>
                                                        <select value={workPayerRule?.workPayer ?? workPayer} disabled={!!workPayerRule} onChange={event => setWorkPayer(event.target.value as ServiceOrderPayer)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm disabled:bg-slate-100">
                                                            {serviceOrderPayers.map(payer => <option key={payer.value} value={payer.value}>{payer.label}</option>)}
                                                        </select>
                                                    </label>
                                                    {workHasMileage && <label className="space-y-1 lg:col-span-2"><span className="text-xs font-bold uppercase text-slate-600">Revisión a los km</span><input required={workType === 'PREVENTIVO'} type="number" min="1" value={workReviewMileage} onChange={event => setWorkReviewMileage(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm" /></label>}
                                                    <label className="flex items-center gap-2 pt-6 text-sm font-semibold text-slate-700 lg:col-span-4">
                                                        <input type="checkbox" checked={workPayerRule?.workAddsToCustomerTotal ?? (workPayer === 'CLIENTE' && workAddsToTotal)} disabled={!!workPayerRule || workPayer !== 'CLIENTE'} onChange={event => setWorkAddsToTotal(event.target.checked)} /> Suma a la factura del cliente
                                                    </label>
                                                    <div className="flex items-end justify-end lg:col-span-5"><button disabled={savingWork} className="inline-flex h-11 items-center gap-2 rounded-lg bg-blue-600 px-5 text-sm font-bold text-white hover:bg-blue-700 disabled:opacity-60"><Plus size={17} /> Agregar trabajo</button></div>
                                                </fieldset>
                                            </form>
                                            <ServiceOrderWorkTable works={workspace.works} disabled={!workspace.canEdit || savingWorkStatus} money={money} onChange={advanceWork} />
                                        </div>
                                    )}

                                    {(activeTab === 'works' || activeTab === 'parts') && (
                                        <div className="space-y-6">
                                            <div className="border-b border-slate-200 pb-6">
                                                <h3 className="text-lg font-extrabold text-slate-950">Repuestos e insumos</h3>
                                                <p className="text-sm text-slate-500">El consumo descuenta inventario; la factura se genera únicamente al cierre.</p>
                                                <fieldset disabled={!workspace.canEdit} className="mt-4 disabled:opacity-70">
                                                    <label className="relative block max-w-xl space-y-1"><span className="text-xs font-bold uppercase text-slate-600">Buscar artículo</span><div className="relative"><Search size={17} className="absolute left-3 top-3 text-slate-400" /><input value={productSearch} onChange={event => setProductSearch(event.target.value)} placeholder="Nombre, SKU o código" className="h-11 w-full rounded-lg border border-slate-300 pl-9 pr-3 text-sm" /></div>{productResults.length > 0 && <div className="absolute z-20 mt-1 w-full rounded-md border border-slate-200 bg-white p-1 shadow-xl">{productResults.map(product => <button type="button" key={product.id} onClick={() => addDraftPart(product)} className="flex w-full items-center justify-between rounded px-3 py-2 text-left hover:bg-blue-50"><span><span className="block text-sm font-semibold text-slate-900">{product.sku} · {product.name}</span><span className="text-xs text-slate-500">Disponible {product.stockQuantity}</span></span><span className="text-sm font-bold text-blue-700">{money(product.price)}</span></button>)}</div>}</label>
                                                    {draftParts.length > 0 && (
                                                        <div className="mt-4 space-y-2">
                                                            {draftParts.map(item => {
                                                                const rule = payerRules?.find(rule => rule.serviceType === item.serviceType);
                                                                const fieldClass = 'h-10 w-full rounded-md border border-slate-300 px-2 text-sm disabled:bg-slate-100';
                                                                return (
                                                                    <div key={item.draftId} className="space-y-2 rounded-md border border-slate-200 bg-slate-50 p-3">
                                                                        <div className="flex items-center justify-between gap-2">
                                                                            <div><div className="text-sm font-bold text-slate-900">{item.sku} · {item.name}</div><div className="text-xs text-slate-500">Disponible {item.stockQuantity}</div></div>
                                                                            <button type="button" aria-label="Quitar repuesto o insumo" onClick={() => setDraftParts(previous => previous.filter(row => row.draftId !== item.draftId))} className="flex h-9 w-9 items-center justify-center rounded-md border border-red-200 bg-white text-red-600 hover:bg-red-50"><Trash2 size={16} /></button>
                                                                        </div>
                                                                        <div className="grid gap-2 sm:grid-cols-2 xl:grid-cols-4">
                                                                            <label className="space-y-1 text-xs font-semibold text-slate-600">Cantidad
                                                                                <input type="number" min="1" max={item.stockQuantity} value={item.quantity} onChange={event => updateDraftPart(item.draftId, { quantity: Number(event.target.value) })} className={fieldClass} />
                                                                            </label>
                                                                            <label className="space-y-1 text-xs font-semibold text-slate-600">Tipo de consumo
                                                                                <select value={item.lineType} onChange={event => updateDraftPart(item.draftId, { lineType: event.target.value as DraftPart['lineType'] })} className={fieldClass}><option>REPUESTO</option><option>INSUMO</option></select>
                                                                            </label>
                                                                            <label className="space-y-1 text-xs font-semibold text-slate-600">Tipo de servicio
                                                                                <select value={item.serviceType} onChange={event => updateDraftPart(item.draftId, { serviceType: event.target.value as ServiceOrderWorkType, reviewMileage: '' })} className={fieldClass}>
                                                                                    {serviceOrderWorkTypes.map(type => <option key={type.value} value={type.value}>{type.label}</option>)}
                                                                                </select>
                                                                            </label>
                                                                            <label className="space-y-1 text-xs font-semibold text-slate-600">Pagador{rule ? ' según regla' : ''}
                                                                                <select value={rule?.partPayer ?? item.payer} disabled={!!rule} onChange={event => updateDraftPart(item.draftId, { payer: event.target.value as ServiceOrderPayer })} className={fieldClass}>
                                                                                    {serviceOrderPayers.map(payer => <option key={payer.value} value={payer.value}>{payer.label}</option>)}
                                                                                </select>
                                                                            </label>
                                                                            {(item.serviceType === 'PREVENTIVO' || item.serviceType === 'REVISION_PLAN') && (
                                                                                <label className="space-y-1 text-xs font-semibold text-slate-600">Revisión a los km
                                                                                    <input type="number" min="1" value={item.reviewMileage} onChange={event => updateDraftPart(item.draftId, { reviewMileage: event.target.value })} className={fieldClass} />
                                                                                </label>
                                                                            )}
                                                                        </div>
                                                                    </div>
                                                                );
                                                            })}
                                                            <div className="flex justify-end pt-2"><button type="button" onClick={confirmParts} disabled={savingParts} className="inline-flex h-11 items-center gap-2 rounded-lg bg-blue-600 px-5 text-sm font-bold text-white hover:bg-blue-700 disabled:opacity-60"><Check size={17} /> {savingParts ? 'Registrando...' : 'Confirmar consumo'}</button></div>
                                                        </div>
                                                    )}
                                                </fieldset>
                                            </div>
                                            <div className="overflow-x-auto"><table className="min-w-full text-sm"><thead className="border-b border-slate-200 text-left text-xs font-bold uppercase text-slate-500"><tr><th className="px-3 py-3">Artículo</th><th className="px-3 py-3">Tipo</th><th className="px-3 py-3">Pagador</th><th className="px-3 py-3 text-right">Cantidad</th><th className="px-3 py-3 text-right">Total</th></tr></thead><tbody className="divide-y divide-slate-100">{workspace.parts.map(part => <tr key={part.id}><td className="px-3 py-3"><div className="font-semibold text-slate-900">{part.productName}</div><div className="text-xs text-slate-500">{part.sku}</div></td><td className="px-3 py-3 text-slate-600">{part.lineType}</td><td className="px-3 py-3 text-slate-600">{part.payer}</td><td className="px-3 py-3 text-right">{part.quantity} {part.unitCode}</td><td className="px-3 py-3 text-right font-semibold">{money(part.subTotal)}</td></tr>)}{workspace.parts.length === 0 && <tr><td colSpan={5} className="px-3 py-8 text-center text-slate-500">No hay consumos registrados.</td></tr>}</tbody></table></div>
                                        </div>
                                    )}

                                    {activeTab === 'closure' && (
                                        <div className="space-y-6">
                                            <div><h3 className="text-lg font-extrabold text-slate-950">Cierre, entrega y facturación</h3><p className="text-sm text-slate-500">Valida el expediente completo antes de entregar el vehículo.</p></div>
                                            <div className="grid gap-3 sm:grid-cols-3">
                                                <div className={`rounded-md border p-3 ${workspace.hasDiagnosis ? 'border-emerald-200 bg-emerald-50' : 'border-amber-200 bg-amber-50'}`}><div className="text-xs font-bold uppercase text-slate-600">Diagnóstico</div><div className="mt-1 text-sm font-bold">{workspace.hasDiagnosis ? 'Completo' : 'Pendiente'}</div></div>
                                                <div className={`rounded-md border p-3 ${workspace.allWorksCompleted ? 'border-emerald-200 bg-emerald-50' : 'border-amber-200 bg-amber-50'}`}><div className="text-xs font-bold uppercase text-slate-600">Trabajos</div><div className="mt-1 text-sm font-bold">{workspace.allWorksCompleted ? 'Realizados' : 'Hay pendientes'}</div></div>
                                                <div className="rounded-md border border-blue-200 bg-blue-50 p-3"><div className="text-xs font-bold uppercase text-slate-600">Total estimado</div><div className="mt-1 text-sm font-extrabold text-blue-800">{money(workspace.estimatedCustomerTotal)}</div></div>
                                            </div>

                                            {workspace.order.status !== 'FINALIZADA' && workspace.order.status !== 'CERRADA' && workspace.order.status !== 'CANCELADA' && (
                                                <div className="grid gap-6 lg:grid-cols-2">
                                                    <div className="space-y-3">
                                                        <label className="flex items-center gap-3 rounded-md border border-slate-200 p-3 text-sm font-semibold"><input type="checkbox" checked={allServicesCompleted} onChange={event => setAllServicesCompleted(event.target.checked)} /> Servicios terminados</label>
                                                        <label className="flex items-center gap-3 rounded-md border border-slate-200 p-3 text-sm font-semibold"><input type="checkbox" checked={materialsProcessed} onChange={event => setMaterialsProcessed(event.target.checked)} /> Repuestos e insumos procesados</label>
                                                        <label className="flex items-center gap-3 rounded-md border border-slate-200 p-3 text-sm font-semibold"><input type="checkbox" checked={noPendingTechnicalNotes} onChange={event => setNoPendingTechnicalNotes(event.target.checked)} /> Sin pendientes técnicos</label>
                                                    </div>
                                                    <div className="space-y-3">
                                                        <label className="block space-y-1"><span className="text-xs font-bold uppercase text-slate-600">Fecha y hora de salida</span><input type="datetime-local" value={exitDateTime} onChange={event => setExitDateTime(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm" /></label>
                                                        <label className="block space-y-1"><span className="text-xs font-bold uppercase text-slate-600">Recibido por usuario</span><input value={customerSignatureName} onChange={event => setCustomerSignatureName(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm" placeholder="Nombre del usuario que recibe" /></label>
                                                        <label className="block space-y-1"><span className="text-xs font-bold uppercase text-slate-600">Notas de entrega</span><textarea value={deliveryNotes} onChange={event => setDeliveryNotes(event.target.value)} className="min-h-24 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" /></label>
                                                    </div>
                                                    <div className="flex flex-wrap justify-between gap-3 lg:col-span-2"><button type="button" onClick={cancelOrder} className="inline-flex h-11 items-center gap-2 rounded-lg border border-red-200 px-4 text-sm font-bold text-red-700 hover:bg-red-50"><XCircle size={17} /> Anular orden</button><button type="button" onClick={closeOrder} disabled={savingClosure || !workspace.canClose || !allServicesCompleted || !materialsProcessed || !noPendingTechnicalNotes} className="inline-flex h-11 items-center gap-2 rounded-lg bg-emerald-600 px-5 text-sm font-bold text-white hover:bg-emerald-700 disabled:cursor-not-allowed disabled:opacity-50"><CheckCircle2 size={17} /> {savingClosure ? 'Finalizando...' : 'Finalizar orden'}</button></div>
                                                </div>
                                            )}

                                            {workspace.canInvoice && !workspace.invoice && (
                                                <div className="flex flex-col gap-4 border-t border-slate-200 pt-5 sm:flex-row sm:items-end sm:justify-between"><label className="w-full max-w-xs space-y-1"><span className="text-xs font-bold uppercase text-slate-600">Medio de pago</span><select value={paymentMethod} onChange={event => setPaymentMethod(event.target.value)} className="h-11 w-full rounded-lg border border-slate-300 px-3 text-sm"><option value="Cash">Efectivo</option><option value="Card">Tarjeta</option><option value="Transfer">Transferencia</option><option value="Credit">Crédito</option></select></label><button type="button" onClick={generateInvoice} disabled={generatingInvoice} className="inline-flex h-11 items-center justify-center gap-2 rounded-lg bg-blue-600 px-5 text-sm font-bold text-white hover:bg-blue-700 disabled:opacity-60"><FileText size={17} /> {generatingInvoice ? 'Generando...' : 'Generar factura'}</button></div>
                                            )}

                                            {workspace.order.status === 'FINALIZADA' && !workspace.invoice && !workspace.canInvoice && (
                                                <p className="rounded-md bg-slate-100 p-3 text-sm text-slate-700">La orden está finalizada y no tiene líneas con importe cobrable al cliente.</p>
                                            )}

                                            {workspace.invoice && (
                                                <div className="flex flex-col gap-3 rounded-md border border-emerald-200 bg-emerald-50 p-4 sm:flex-row sm:items-center sm:justify-between"><div><div className="text-xs font-bold uppercase text-emerald-700">Factura generada</div><div className="mt-1 text-lg font-extrabold text-emerald-950">{workspace.invoice.invoiceNumber}</div><div className="text-sm text-emerald-800">{new Date(workspace.invoice.date).toLocaleString()} · {workspace.invoice.paymentMethod}</div></div><div className="text-2xl font-extrabold text-emerald-900">{money(workspace.invoice.totalAmount)}</div></div>
                                            )}

                                            {(workspace.order.statusHistory || []).length > 0 && <div className="border-t border-slate-200 pt-5"><h4 className="text-sm font-extrabold text-slate-900">Trazabilidad</h4><div className="mt-3 space-y-2">{(workspace.order.statusHistory || []).map(history => <div key={history.id} className="flex flex-col justify-between gap-1 border-l-2 border-slate-200 pl-3 text-sm sm:flex-row"><span><strong>{history.status}</strong>{history.notes ? ` · ${history.notes}` : ''}</span><span className="text-xs text-slate-500">{new Date(history.changedAt).toLocaleString()} {history.changedByName ? `· ${history.changedByName}` : ''}</span></div>)}</div></div>}
                                        </div>
                                    )}
                                </div>
                            </div>
                        )}
                    </main>
                </div>
            )}
        </div>
    );
};

export default ServiceOrders;
