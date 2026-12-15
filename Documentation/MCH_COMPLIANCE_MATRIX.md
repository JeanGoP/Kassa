# Matriz De Cumplimiento MCH Posventa v6

Fuente normativa: `Documentation/specs/Especificacion_API_Posventa_MCH_v6.docx`.

Extraccion auxiliar: `Documentation/specs/Especificacion_API_Posventa_MCH_v6.extracted.md`.

Ultima revision: 2026-08-18.

Estados:

- Cumple: el sistema/API ya expone o soporta razonablemente el requisito.
- Parcial: existe una primera capa, pero faltan campos, reglas o documentacion.
- No cumple: no hay soporte actual claro en modelo o API.
- Requiere decision: depende de definicion operativa, despliegue o alcance acordado con MCH.

## Resumen Ejecutivo

La integracion MCH existente es una primera capa readonly util, pero aun no cumple totalmente la especificacion v6. Lo mas importante ya presente es: endpoint REST JSON, API key, paginacion, filtro por empresa/sucursal/fechas/modificado_desde en varios recursos, datos base de empresas, sucursales, terceros, catalogo, inventario, ventas, compras y ordenes de servicio.

Brechas principales:

- Vehiculo maestro por VIN/chasis y catalogos formales de marca/modelo implementados y relacionados.
- El catalogo avanzado de articulos ya cubre clasificacion cerrada, origen, fabricante, aplicabilidad, equivalencias, sustituciones, kits y reposicion.
- Garantias de fabricante ya cubren el ciclo desde deteccion hasta factura y pago; los registros anteriores a la migracion se exponen como historicos incompletos sin suponer datos.
- Unidades cerradas, conversiones compra/base/venta, cantidades decimales y kardex por sucursal/ubicacion ya estan implementados. Las entradas de mercancia seleccionan una ubicacion de recepcion explicita y la conservan para trazabilidad y reversos.
- Las ventas ya preservan devoluciones y notas credito ligadas al documento original. Tambien distinguen dinero recibido, cambio y anticipos de cliente constituidos o aplicados mediante un libro auxiliar trazable; las compras conservan recepcion efectiva y pedido asociado.
- Personal y datos empresariales ya estan expuestos; la API cuenta con contrato de campos/tipos y politica operativa de versionamiento, limites, rotacion, disponibilidad y sandbox.

## Requisitos Transversales

| ID | Requisito | Estado | Evidencia / Brecha |
| --- | --- | --- | --- |
| MCH-T01 | API REST sobre HTTPS, JSON | Cumple | API JSON y redireccion HTTPS en produccion respetando `X-Forwarded-Proto`; ruta canonica `/api/integrations/mch/v1`. |
| MCH-T02 | Credencial de servicio readonly para MCH | Cumple | Usa `X-MCH-API-Key`; todos los endpoints son `GET` y el alcance se resuelve con `AllowedTenantIds`. |
| MCH-T03 | Aislamiento por credencial en servidor | Cumple | `ValidateAccess` exige API key y ahora exige `AllowedTenantIds`; `ApplyTenantScope` siempre filtra por tenants autorizados. |
| MCH-T04 | Alcance ampliable a nuevas razones sociales | Cumple | `Integrations:MCH:AllowedTenantIds` permite varios tenants sin cambiar respuestas. |
| MCH-T05 | Revocacion y rotacion documentada | Cumple | `ApiKeys` admite convivencia de clave vigente/nueva y el procedimiento esta en `MCH_API_OPERATIONS.md`. |
| MCH-T06 | Disponibilidad y ventana de mantenimiento | Cumple | `/health`, objetivo, ventana, avisos, codigos y recuperacion estan definidos en `MCH_API_OPERATIONS.md`. |
| MCH-T07 | Filtros empresa, marca, sucursal, fechas, modificado_desde | Cumple | `MchQuery` aplica los filtros transversales en los recursos correspondientes, incluida marca formal en sucursales, articulos, inventario, ventas, compras, vehiculos y ordenes. |
| MCH-T08 | Paginacion obligatoria | Cumple | `PageSize`, `ContinuationToken`, `NextContinuationToken`. |
| MCH-T09 | Identificadores estables | Cumple | Usa IDs internos no reutilizados; personal usa IDs compuestos con origen documentado. |
| MCH-T10 | creado_en y modificado_en con zona horaria | Cumple | El filtro MCH serializa `DateTime` y `DateTimeOffset` en ISO 8601 UTC y responde `X-MCH-Time-Zone: UTC`. |
| MCH-T11 | Anulaciones/eliminados siguen consultables | Parcial | Las ordenes de taller anuladas conservan fecha, motivo, responsable e historial y siguen disponibles en MCH; falta completar el mismo patron en ventas, compras y otros documentos. |
| MCH-T12 | Valores monetarios indican IVA | Parcial | Ventas/compras exponen impuestos en lineas; no todos los recursos indican si incluyen IVA. |
| MCH-T13 | Todo recurso trae empresa, marca y sucursal | Cumple | Empresa y sucursal se exponen por hecho; la marca se toma del vehiculo o de cada articulo/linea y nunca se infiere desde la sucursal. |
| MCH-T14 | Cantidades numericas decimales | Cumple | Stock, ventas, compras, partes de taller, alistamientos, garantias y movimientos usan cantidades decimales y conservan cantidad en unidad base. |
| MCH-T15 | Unidades cerradas y por registro | Cumple | `UnitsOfMeasure` es catalogo cerrado y autoprovisionado por empresa. Cada linea y movimiento conserva unidad declarada, factor y cantidad base. El formulario de traslados indica la unidad enviada y usa mL cuando es la unidad base del producto. |

## Recursos

| Recurso | Estado | Endpoint / Ubicacion | Brechas principales |
| --- | --- | --- | --- |
| Empresas | Cumple | `GET /api/integrations/mch/companies`; modulo interno `Tenants` | NIT obligatorio en altas/ediciones, razon social, estado y fechas UTC. |
| Sucursales | Cumple | `GET /api/integrations/mch/branches` | Conserva empresa, marca principal y estado. También expone centro de costo y tipo de taller. El maestro interno permite consultar las ubicaciones de bodega del punto. |
| Clientes | Parcial | `GET /api/integrations/mch/customers` | El maestro interno conserva nombres y apellidos, tipo de documento como codigo, departamento, identificacion territorial DIVIPOLA, direccion urbana o rural y DV calculado del NIT. El DV permanece separado de la identificacion y el contrato MCH conserva sus campos actuales. |
| Proveedores | Cumple | `GET /api/integrations/mch/suppliers`; modulo interno `Suppliers` | Incluye identificacion, contacto, clasificacion OFICIAL/TERCERO y marca representada cuando corresponde. |
| Catalogo de articulos | Cumple | `GET /api/integrations/mch/article-catalog`; modulo interno `Products` | Incluye jerarquia cerrada de categorias, origen original/homologo/generico, marca, fabricante, catalogo oficial, estado, aplicabilidad por modelo con fuente, equivalencias, sustituciones dirigidas con vigencia, referencias simples/kits y composicion, unidades/conversiones, dimensiones, tiempos y parametros de reposicion. |
| Unidades de medida | Cumple | `GET /api/integrations/mch/units`; maestro interno de articulos | Lista cerrada por empresa con codigo, nombre, simbolo, fraccionamiento y estado; las unidades operativas base se crean automaticamente cuando una empresa aun no tiene catalogo. |
| Inventario | Cumple | `GET /api/integrations/mch/inventory`; `GET /api/integrations/mch/inventory-movements`; modulo `Inventory` | La sucursal actua como bodega; expone unidad base, ubicaciones y saldos, costo, min/max y kardex con unidad, conversion, documento y usuario. |
| Ventas | Cumple | `GET /api/integrations/mch/sales`; POS e historial de ventas | Cada linea preserva referencia, marca, cantidad/unidad, precio, descuento, impuestos, total, costo y clasificacion. Las devoluciones y notas credito son documentos trazables contra la factura original; controlan cantidades parciales y distinguen si reintegran inventario. Como extension contable no exigida por MCH v6, la venta expone valor recibido, cambio, anticipo constituido y anticipo aplicado; el saldo completo se conserva en el libro interno por cliente sin alterar cantidades facturadas ni inventario. Las facturas originadas en una cotizacion exponen su numero de origen y cada linea conserva el detalle cotizado, permitiendo entregas parciales sin exceder la cantidad acordada. Los costos anteriores a la migracion del punto 7 permanecen en cero porque no existe una fuente historica confiable para reconstruirlos. |
| Compras | Cumple | `GET /api/integrations/mch/purchases`; entradas de mercancia | Expone factura y fecha del proveedor, recepcion efectiva, bodega/ubicacion, pedido y fecha asociados, proveedor oficial/tercero y marca representada. Cada linea conserva marca, cantidad decimal, unidad exacta, cantidad base, costo unitario y total. |
| Ordenes de taller | Cumple | `GET /api/integrations/mch/service-orders`; modulo interno `ServiceOrders` | El expediente conserva ingreso, fecha prometida opcional, técnico de recepción, evidencias, firma, diagnóstico y su aprobación, trabajos, consumos, cierre y factura. Cada línea puede tener un técnico distinto del punto. MCH conserva el nombre y expone el identificador de técnico cuando está registrado, además del tiempo estimado y real. Cambiar el trabajo actualiza la OT en el feed incremental. El cronómetro guarda intervalos y motivos de pausa para el seguimiento interno. Los consumos descuentan inventario al confirmarse y la facturación reutiliza esos movimientos. |
| Vehiculos UIO | Cumple | `GET /api/integrations/mch/vehicles`; modulo interno `Vehicles` | Maestro por VIN unico de 17 caracteres, marca/modelo formal, motor, placa, fecha de venta, propietario vigente e historial, kilometraje, sucursal, historial por chasis y revisiones atendidas. |
| Ordenes de alistamiento | Cumple | `GET /api/integrations/mch/preparation-orders`; modulo interno `PreparationOrders` | Implementa solicitud comercial, vehiculo por chasis, empresa/sucursal/marca, fechas, ejecutante, consumos y hallazgos. Al completar, los consumos con articulo descuentan inventario y generan movimiento documental. |
| Garantias fabricante | Cumple | `GET /api/integrations/mch/warranties`; modulo interno `Warranties` | Reclamacion por vehiculo y orden origen, tipo, deteccion, causa, falla, pieza causante, reemplazos, mano de obra, estado de marca con historia, autorizacion, radicacion, resultado, valoracion, factura que agrupa garantias y pago. Los registros previos quedan marcados `IsLegacyRecord`. |
| Marcas | Cumple | `GET /api/integrations/mch/brands`; modulo interno `VehicleCatalogs` | Catalogo cerrado por empresa, con codigo, nombre, estado y relaciones explicitas. |
| Personal | Cumple | `GET /api/integrations/mch/personnel`; usuarios, tecnicos y jefes de taller | Identificador estable por origen, empresa, sucursal, nombre, cargo/especialidad, contacto, estado y fechas UTC. La programación y las categorías de ausencia se gestionan en la API interna autorizada por punto. |
| Modelos | Cumple | `GET /api/integrations/mch/models`; modulo interno `VehicleCatalogs` | Catálogo por marca y empresa. El recurso agrega año modelo, cilindraje, alimentación y alias cuando se registran en el maestro. |

## Checklist Para Cada Cambio

Los expedientes internos de taller aplican permiso de taller y alcance por punto asignado. El mismo alcance limita las órdenes mostradas en el tablero. La API MCH conserva el alcance de integración por empresa y la estructura de sus recursos. El primer trabajo iniciado actualiza el estado y el historial de la OT en una transacción. El ingreso valida VIN, motor y kilometraje y conserva el propietario registrado del vehículo. El número visible usa un consecutivo por punto y año del ingreso para las órdenes nuevas. Se conservan los números históricos.

Las reglas internas de pagador se aplican por empresa y tipo de servicio. El total cobrable de la OT y la factura del cliente excluyen cargos de fábrica e internos. MCH mantiene la trazabilidad de las líneas y usa el criterio de cobro al calcular totales del taller. Los informes 6.1, 6.2 y 6.3 usan el mismo cálculo para pantalla y Excel en la API interna de reportes con permiso y alcance por empresa y punto. El informe 6.2 registra la fecha de finalización por trabajo y permite rastrear las horas contabilizadas hasta la OT, con filtros del vehículo y de la orden. El informe 6.3 reutiliza la disponibilidad de técnicos y las órdenes del punto para la simulación de capacidad y la concentración. El contrato MCH v6 conserva el intercambio de hechos de la OT y sus tiempos estimados y reales.

El informe interno 6.4 lee la base neta y el costo registrado en cada línea de venta y aplica los ajustes según su fecha y efecto en inventario. Se apoya en las clasificaciones comerciales y en las OT para separar mercancía, mano de obra y motos. Para las revisiones de fábrica aplica la tarifa vigente cuando se realizó el servicio y registra el importe en la fecha de reconocimiento configurada por empresa. El detalle identifica líneas pendientes de evidencia. El contrato MCH v6 sigue exponiendo los documentos y su costo original.

El informe interno 6.5 usa el cálculo de utilidad bruta de 6.4 y los centros de costo registrados en sucursales. Un administrador con permiso de reportes puede adjuntar un CSV del ERP para la empresa activa. La conciliación de importes y la cobertura declarada preceden al cálculo de tasas. El CSV sirve como entrada de la consulta. El contrato de integración de MCH conserva su alcance de lectura de hechos operativos.

Antes de cerrar cualquier cambio relevante:

1. Revisar si toca ventas, compras, inventario, productos, taller, garantias, sucursales, tenants, usuarios o reportes.
2. Si toca alguno, revisar esta matriz y el DOCX fuente.
3. Actualizar estados o brechas si el cambio mejora o afecta MCH.
4. Ejecutar `dotnet build TPV.sln -v:m`.
5. Si toca frontend, ejecutar `npm run build` en `TPV.Frontend`.
6. No subir secretos ni credenciales de integracion.
