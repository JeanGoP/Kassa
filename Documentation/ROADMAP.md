# Roadmap Tecnico

## Roadmap MCH Posventa v6

Este roadmap se ejecuta en orden. Un punto se marca como terminado cuando incluye modelo de datos, operacion interna, API MCH, migracion real aplicada y builds. Por acuerdo operativo, durante los puntos 3 al 8 no se regenera `publish/backend`; la publicacion copiable del backend se realiza una sola vez al completar el punto 9. Cada punto si se confirma mediante commit y push.

1. **Terminado - Vehiculos UIO e historial por chasis.** Maestro unico por VIN de 17 caracteres, motor, placa, marca/modelo, propietario vigente e historial, fecha de venta, kilometraje, sucursal, atenciones de taller/alistamiento y revisiones programadas. Endpoint: `GET /api/integrations/mch/vehicles`.
2. **Terminado - Catalogos formales de marcas y modelos.** Maestros cerrados por empresa, modelos dependientes de marca y relaciones explicitas con vehiculos, sucursales, articulos, ordenes, ventas, compras e inventario. Endpoints MCH: `GET /api/integrations/mch/brands` y `GET /api/integrations/mch/models`.
3. **Terminado - Ordenes de taller completas.** Numero visible, empresa/NIT historicos, recepcion y entrega prometida, tipo y origen, estados con historia, anulacion con motivo y responsable, pagador por linea, impacto en factura, revision asociada, tecnicos y tiempos estimados/reales. Endpoint: `GET /api/integrations/mch/service-orders`.
4. **Terminado - Garantias de fabricante.** Reclamacion asociada a vehiculo y orden de taller/alistamiento, tipo y deteccion, causa y pieza causante, piezas reemplazadas, estado propio de la marca con historia, autorizacion, radicacion, aprobacion/rechazo, valoracion, factura agrupable y pago. Endpoint: `GET /api/integrations/mch/warranties`.
5. **Terminado - Unidades e inventario.** Cantidades decimales, catalogo cerrado de unidades, conversiones compra/base/venta, sucursal como bodega, ubicaciones internas, saldos fisicos y movimientos trazables. Las entradas de mercancia exigen y conservan la ubicacion de recepcion; sus anulaciones revierten esa misma ubicacion. Endpoints MCH: `GET /api/integrations/mch/units`, `GET /api/integrations/mch/inventory` y `GET /api/integrations/mch/inventory-movements`.
6. **Terminado - Catalogo avanzado de articulos.** Clasificacion jerarquica cerrada, origen original/homologo/generico, marca, fabricante, catalogo oficial, aplicabilidad por modelo y fuente, equivalencias, sustituciones con vigencia, referencias simples/kits con composicion, dimensiones, tiempos y parametros de reposicion. Endpoint MCH: `GET /api/integrations/mch/article-catalog`.
7. **Terminado - Ventas y compras completas.** Las ventas preservan descuento, costo, marca y clasificacion por linea; las devoluciones y notas credito referencian la factura original, controlan saldos parciales y solo la devolucion fisica reintegra inventario. Las compras conservan recepcion efectiva, pedido y fecha asociados, proveedor oficial/tercero con marca, ubicacion y unidad exacta por linea. Endpoints MCH: `GET /api/integrations/mch/sales` y `GET /api/integrations/mch/purchases`.
8. **Terminado - Personal y datos empresariales.** Endpoint consolidado de usuarios, tecnicos y jefes de taller con identificador estable, cargo, sucursal, estado y fechas UTC. El NIT es obligatorio al crear o editar empresas; sucursales exponen su marca principal y proveedores su condicion oficial/tercero. Endpoint MCH: `GET /api/integrations/mch/personnel`.
9. **Terminado - Requisitos operativos de la API.** Ruta canonica `/v1`, contrato consultable de campos/tipos, salud, fechas UTC explicitas, multiples claves para rotacion sin corte, revocacion, limite por credencial, HTTPS productivo, disponibilidad, mantenimiento, cambios y ambiente de pruebas documentados en `Documentation/MCH_API_OPERATIONS.md`. Al completar este punto se regenera `publish/backend`.

Roadmap MCH Posventa v6: **9 de 9 puntos terminados**.

## Requerimientos de posventa del PDF de 21 páginas

El PDF «Kassa Requerimientos Posventa Jean» amplía el alcance. Los identificadores siguen sus secciones A, B, C y D. El estado de esta tabla describe cobertura funcional, con verificación y publicación sujetas al estado de cada entrega.

| Requisito | Cobertura actual y trabajo pendiente |
| --- | --- |
| A1, A5 | El taller admite centésimas de hora. Traslados y kardex usan la unidad real del movimiento, incluido mL. |
| A2, A3, A6 | Reglas por empresa y tipo para pagador de mano de obra y materiales, formulario reiniciado y guardado de departamento, ciudad, dirección, nombres, apellidos, código de documento y DV calculado. Las reglas deben configurarse con la política de cada empresa. |
| A4 | El inicio de trabajos lleva la orden a EN PROCESO y queda en el historial. Faltan espera con motivo, cierre operativo automático y entrega por firma. El enlace y las aprobaciones corresponden a D1 y D6. |
| B1, B2 | Ingreso con VIN estricto, año, kilometraje, motor requerido y control de duplicados dentro de la empresa. La placa puede omitirse a 0 km o reutilizarse desde el VIN registrado. Faltan motor configurable por marca y modelo, registro de motos sin matrícula con kilometraje y corrección auditada de kilometraje. |
| B3, B4, B5 | Clientes dispone de dirección urbana y rural y catálogo DIVIPOLA. Sucursales conserva empresa, centro de costo, tipo de taller, estado y ubicaciones. Modelos guarda año, cilindraje, alimentación y alias. En los registros previos se completan los nuevos datos cuando se conocen. |
| B6, B7, B8 | Taller conserva el técnico de recepción y permite asignar otro técnico habilitado por línea. Faltan código, aplicabilidad y revisión del catálogo de servicios, valorización de mano de obra de fábrica, clasificación de consumos y cálculo de repuestos procesados. |
| B9, B10 | La recepción ya guarda firma gráfica. Faltan identidad y firma de entrega, firma de personal, soporte de aprobaciones y traslados con varias líneas y etapas de solicitud, envío y recepción. |
| B11, B12, B13 | Las nuevas OT reciben un consecutivo por punto y año del ingreso en Colombia. Los números históricos se conservan. Ya existen anticipos de cliente y facturas originadas en cotización. Faltan pago mixto y anticipos en facturación de taller, precio oficial bloqueado y tratamiento de faltantes y mano de obra en cotización. |
| C1, C2 | El expediente exige permiso y alcance por punto. El cronómetro por técnico guarda intervalos y motivos de pausa. Técnicos permite programar turnos, registrar ausencias y consultar las horas disponibles por punto y período. Faltan solicitudes de traslado, registro de consentimiento y protección de cédula. |
| C3, C4 | Faltan plan de revisiones vigente por modelo, siguiente parada, control por VIN y recordatorios. Garantías ya tienen reclamo, historia y factura agrupada. Faltan catálogos administrables, fecha de venta verificable, y pagos parciales. |
| C5, C6, C7 | Cotización ya se puede convertir en venta. Faltan tratamiento del faltante, pedido con anticipo o garantía y conversión a OT. Faltan vínculo y causa de retrabajo, origen de la moto y vendedor real separado del cajero. |
| C8, C9, C10 | Faltan órdenes al proveedor con tránsito, campañas y boletines en el historial por VIN, y completar los 18 informes del PDF. |
| C11, C12 | Faltan las reglas de comisiones por cargo, liquidación y fórmula de pedido sugerido por referencia y bodega. El PDF asigna a Jean la definición del método de pedido. |
| C13, C14 | La API MCH v1 ya ofrece lectura e incremental. Faltan publicación versionada de catálogos con IDs globales, autoridad del maestro, alcances independientes por consumidor y sincronización incremental estable de hijos. |
| D1, D2, D3 | Faltan WhatsApp oficial, soporte de aprobación y PDF de OT con ambas firmas según diseño acordado. La facturación al cliente excluye líneas de fábrica e internas. Falta liquidación de fábrica por período con tarifa vigente. |
| D4, D5, D6, D7 | Existe vínculo cotización–factura. Faltan conversión a OT o pedido, cita sugerida con capacidad real, enlace privado de seguimiento y aprobaciones, y línea de tiempo completa por VIN. |
| D8, D9, D10 | Existen composiciones y relaciones de artículos. Faltan versiones de kits por parada, carga desde Excel, bandeja de sustitutos y reglas de garantía, y kit comercial con disponibilidad y facturación de componentes. |
| D11, D12, D13 | Faltan integración CRM para alistamientos, auditoría y autorización del cliente con sincronización a cartera, y conciliación de pedido, recepción y factura electrónica con el ERP. CRM, ERP y cartera son sistemas externos a Kassa. |

El informe **6.1 Taller operativo** incluye entradas, antigüedad, vencimientos, puntualidad y estadía con exportación Excel. Quedan tickets netos de IVA y devoluciones. Las líneas históricas carecen de una relación completa entre repuesto, impuesto y ajuste de venta. **6.2 Indicadores de técnicos** calcula utilización, eficiencia y productividad con la jornada disponible, intervalos cerrados de trabajo y el tiempo estándar registrado en trabajos terminados de cliente o fábrica. Permite consultar por período, punto, técnico, marca, modelo y tipo de orden. Incluye detalle por OT y técnico y exportación a Excel con las hojas Resumen, Técnicos y Órdenes. La referencia de utilización por empresa se configura mediante `Reports:TechnicianPerformance:UtilizationRange:<empresaId>:Minimum` y `Maximum` bajo la misma sección. El valor predeterminado es 85–95 %.

**6.3 Capacidad del taller** calcula técnicos y bahías por punto y período a partir del promedio de horas disponibles de los técnicos programados y la demanda prevista por tipo de servicio. Incluye concentración de OT por técnico de cabecera, detalle operativo y Excel. Los valores iniciales por empresa se configuran en `Reports:WorkshopCapacity:<empresaId>:UtilizationTargetPercent` y `Reports:WorkshopCapacity:<empresaId>:BaysPerTechnician` y sus predeterminados son 85 % y 1,5. El usuario puede ajustarlos para el escenario. La capacidad de agenda continúa como parte de D5.

**6.4 Utilidad bruta** consulta ventas netas de impuestos y de ajustes, costo de la venta, margen por corriente, mano de obra del cliente y revisiones reconocidas por fábrica con tarifa vigente. Incluye consolidado, puntos, documentos y Excel. La utilidad queda pendiente cuando faltan datos verificables. La empresa configura la correspondencia de categorías, las tarifas y las fechas de reconocimiento en `Reports:GrossProfit:<empresaId>`. Las valoraciones de fábrica fuera de las revisiones cubiertas requieren soporte separado.

Cada empresa puede configurar tres listas para utilidad bruta.

- `Classifications` relaciona la ruta histórica de categoría `Path` con `Stream`. Use `REPUESTOS`, `LUBRICANTES`, `ACCESORIOS`, `INSUMOS`, `MANO_DE_OBRA`, `MOTOS` o `FUERA_POSVENTA`. Sin una regla aplica el nombre reconocido de la categoría más específica.
- `ReviewTariffs` requiere `BrandId`, `ReviewMileage`, `From` y `Amount` en COP sin IVA. `Until` fija el último día de vigencia. `ModelId` y `FuelSystem` permiten acotar la tarifa. Si dos tarifas coinciden se muestra la incidencia en el documento.
- `ReviewRecognitions` registra `OrderId`, `ReviewMileage` y `RecognizedOn` según el soporte del fabricante. Las fechas se indican como `AAAA-MM-DD`. La tarifa se busca en la fecha de realización y el valor reconocido aparece en el período de `RecognizedOn`.

**6.5 Absorción de posventa** reutiliza la utilidad bruta de 6.4 y recibe los gastos del ERP en un CSV mensual. El cálculo por punto requiere cierre explícito de ventas, servicio y gastos, utilidad bruta verificable y coincidencia con el total de control del ERP. El consolidado suma los puntos y agrega una vez el gasto sin centro. El archivo se usa durante la consulta y puede compartirse como Excel junto con su detalle y hash. El acceso requiere el rol administrador y permiso de reportes. Quedan los informes 6.6 a 6.18.

La plantilla contiene los centros de costo con una asignación única al punto y el cierre de gastos sin centro. Las filas `GASTO` identifican fecha contable, cuenta, centro, área, documento, línea e importe neto en COP. Debe haber un cierre con `total_control` por cada centro completo y otro para el gasto central, incluso si este último fue cero. El control corresponde al total de filas `APLICADO` antes de las exclusiones. Las cuentas de paso se configuran con `Reports:PostSalesAbsorption:<empresaId>:ExcludedAccounts` y `ExcludedAccountPrefixes`. Los documentos `ERROR` se conservan en el detalle con su motivo de exclusión. Para cambiar el centro de costo de un punto, verifique la asignación al preparar cierres históricos.

## Prioridad Alta

- Cerrar brechas de cumplimiento frente a `Documentation/MCH_COMPLIANCE_MATRIX.md`.
- Cerrar todas las APIs internas con autenticacion.
- Rotar la clave de SQL Server que estuvo versionada.
- Mover secretos a variables de entorno o Secret Manager.
- Revisar permisos finos por modulo: ventas, compras, inventario, caja, reportes y administracion.
- Agregar transacciones en operaciones que modifican stock o caja.

## Prioridad Media

- Reducir advertencias de nulabilidad en backend.
- Corregir lint del frontend.
- Agregar pruebas de servicios para ventas, compras, stock, multiempresa y citas.
- Documentar despliegue de backend y frontend.

## Prioridad Baja

- Lazy loading por rutas en React para reducir el bundle inicial.
- Mejorar README funcional con capturas.
- Unificar idioma y mensajes de error.
