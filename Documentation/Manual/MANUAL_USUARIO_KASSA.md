# MANUAL DEL USUARIO FINAL DE KASSA

**Actualizado el 15 de diciembre de 2026**

**Alcance:** operación comercial, inventario y posventa.

> Las capturas usan datos ficticios o anonimizados. Los nombres de campos y botones se presentan en mayúsculas para coincidir con la interfaz.

## 1. ACCESO Y NAVEGACIÓN

![Inicio de sesión](assets/00_login.png)

1. Abra <https://www.kassapp.com/>.
2. Escriba el USUARIO y la CONTRASEÑA.
3. Seleccione INICIAR SESIÓN.
4. Confirme la empresa y la sucursal.

![Panel principal](assets/01_dashboard.png)

El panel resume ventas, órdenes activas, inventario bajo, clientes nuevos y estados del taller. Use BUSCAR EN EL MENÚ para localizar una opción, contraiga la navegación cuando necesite más espacio y utilice los accesos frecuentes para iniciar ventas, cotizaciones, citas, expedientes o consultas de inventario. Las opciones visibles dependen de los permisos del rol.

## 2. CONFIGURACIÓN INICIAL

1. En ADMINISTRACIÓN > EMPRESAS registre RAZÓN SOCIAL y NIT.
2. En CATÁLOGOS > SUCURSALES registre cada punto con empresa, centro de costo, tipo de taller, estado, marca y jefe de taller cuando aplique. Consulte sus zonas en UBICACIONES DE BODEGA.
3. En ADMINISTRACIÓN > ROLES Y PERMISOS configure el acceso mínimo necesario.
4. En ADMINISTRACIÓN > USUARIOS asigne empresa, sucursal y rol.

![Sucursales](assets/24_sucursales.png)

Cada sucursal funciona como una bodega. Una sucursal inactiva conserva sus ubicaciones e información y queda cerrada para nuevos ingresos de taller.

## 3. CATÁLOGOS

Antes de operar cree categorías, marcas/modelos, productos, clientes y proveedores. Revise los servicios de moto predeterminados y complete el personal de taller.

En MARCAS Y MODELOS, edite la ficha de cada modelo para registrar el año, cilindraje en cc, alimentación y alias cuando se conozcan. El buscador admite el nombre, código o alias.

![Marcas y modelos](assets/18_marcas_modelos.png)

### PRODUCTOS

1. Abra CATÁLOGOS > PRODUCTOS y seleccione NUEVO PRODUCTO.
2. Registre tipo, SKU, código, nombre, categoría y marca.
3. Defina unidades base, compra y venta con sus factores; active FRACCIONADO cuando admita decimales.
4. Complete precios, impuestos, fabricante, origen, aplicabilidad, equivalencias, sustituciones, kits y reposición.
5. Guarde y compruebe la búsqueda por nombre, SKU o código.

![Producto](assets/16b_nuevo_producto.png)

### CLIENTES Y PROVEEDORES

1. En CLIENTES, seleccione el código de identificación y registre el número. Para NIT, guarde el DV en su propio campo.
2. Complete nombres y apellidos por separado o la razón social. Seleccione departamento y municipio por nombre y código DANE. En el generador elija URBANA para nomenclatura y barrio, o RURAL para corregimiento, vereda y finca. Revise la vista previa, pulse USAR DIRECCIÓN y guarde.
3. En PROVEEDORES, seleccione TERCERO u OFICIAL y asigne la marca al proveedor oficial.

![Cliente](assets/19b_nuevo_cliente.png)

![NIT, DV y municipio](assets/19c_nit_cliente.png)

![Dirección rural](assets/19d_direccion_rural.png)

![Proveedor](assets/20b_nuevo_proveedor.png)

### SERVICIOS DE MOTO Y PERSONAL

1. Abra SERVICIOS MOTO y revise los diez servicios predeterminados.
2. Ajuste nombre, descripción, tiempo estimado, precio fijo antes de IVA, porcentaje de IVA y orden de visualización.
3. Cree servicios adicionales para los trabajos propios del taller y defina su precio e impuesto.
4. En TÉCNICOS registre el personal que ejecuta los trabajos.
5. En JEFES DE TALLER registre los responsables y asígnelos a las sucursales.

![Servicios de moto](assets/21_servicios_moto.png)

![Técnicos](assets/22_tecnicos.png)

### TURNOS Y AUSENCIAS

1. Abra CATÁLOGOS > TÉCNICOS > TURNOS Y AUSENCIAS, seleccione punto y período y pulse CONSULTAR.
2. Pulse NUEVO TURNO y guarde el inicio y fin en hora de Colombia. Para los descansos, registre bloques separados. Para repetir una jornada, indique la fecha final y los días de la semana.
3. Pulse NUEVA AUSENCIA, indique categoría e intervalo y guarde. Kassa descuenta el tiempo que se cruza con los turnos del mismo punto. Si dos ausencias coinciden, el tiempo común se descuenta una sola vez.
4. Revise las horas disponibles por técnico. Puede corregir o anular cada registro desde su fila.

![Turnos, ausencias y horas disponibles](assets/22a_turnos_ausencias.png)

![Programación de turno nocturno recurrente](assets/22b_programar_turno.png)

## 4. CAJA, VENTAS Y COTIZACIONES

1. Abra CAJA, cuente el efectivo y registre SALDO INICIAL.
2. En PUNTO DE VENTA seleccione cliente y artículos.
3. Revise cantidades, precios, descuentos, impuestos y total.
4. Seleccione PAGAR y elija el medio. Si el cliente tiene saldo a favor, escriba el valor que desea usar o seleccione USAR SALDO; el sistema descuenta ese anticipo del valor pendiente por recibir.
5. Registre el MONTO RECIBIDO. Cuando el cliente entregue más dinero que el total pendiente, active GUARDAR EXCEDENTE COMO ANTICIPO para conservarlo a su favor; si no lo activa, el excedente se calcula como cambio.
6. Confirme el pago y entregue el comprobante. Este discrimina el dinero recibido, el anticipo aplicado o creado, el cambio y el nuevo saldo del cliente.
7. Al terminar, concilie y cierre caja con el SALDO FINAL real. La caja contabiliza el dinero efectivamente retenido, sin duplicar los anticipos aplicados.

![Punto de venta](assets/02_punto_venta.png)

En COTIZACIONES registre solicitante, artículos y cantidades; guarde y genere el PDF. Cuando un artículo tenga porcentaje de utilidad, el precio sugerido se calcula desde su costo de inventario y contempla el IVA si está configurado como incluido. La cantidad cotizada no reserva ni descuenta inventario.

### FACTURAR UNA COTIZACIÓN POR ENTREGAS

1. En la confirmación seleccione CONVERTIR EN VENTA. Para retomar una cotización, abra REPORTES > COTIZACIONES EMITIDAS y use FACTURAR PENDIENTES.
2. Seleccione o cree el cliente. La primera factura lo deja asociado a la cotización.
3. El punto de venta carga solo las líneas pendientes con existencia en la sucursal. Registre la cantidad que realmente entregará.
4. Confirme el pago. La factura conserva la COTIZACIÓN ORIGEN y el inventario descuenta únicamente lo entregado.
5. Si recibe dinero por mercancía todavía pendiente, active GUARDAR EXCEDENTE COMO ANTICIPO.
6. Cuando llegue el saldo, regrese a la cotización, facture las unidades pendientes y aplique el anticipo disponible.

Ejemplo: cotice 10, facture y entregue 8, y conserve como anticipo el valor de 2. La cotización queda PARCIAL hasta facturar las 2 unidades restantes. En HISTORIAL DE VENTAS cada factura muestra su cotización de origen.

### CONSULTAR ANTICIPOS DE CLIENTES

1. Abra OPERACIONES > ANTICIPOS DE CLIENTES.
2. Busque por nombre o identificación y seleccione el cliente.
3. Revise el SALDO DISPONIBLE y cada movimiento: RECIBIDO aumenta el saldo y APLICADO lo disminuye.
4. Use la factura, referencia, sucursal, fecha y forma de pago para auditar el origen o la aplicación del valor.

Las cuentas con saldo cero permanecen disponibles para consulta histórica. Los anticipos no se editan ni se borran desde esta pantalla; se constituyen y aplican al confirmar ventas para conservar la trazabilidad.

## 5. ENTRADAS DE MERCANCÍA

1. Abra OPERACIONES > ENTRADAS DE MERCANCÍA > NUEVA ENTRADA.
2. Seleccione proveedor y registre fechas, factura o remisión.
3. Seleccione SUCURSAL, RECEPCIÓN EFECTIVA y UBICACIÓN DE RECEPCIÓN.
4. Registre pedido asociado cuando exista.
5. Agregue artículos con cantidad, unidad exacta, costo e impuesto.
6. Agregue flete cuando aplique, verifique y guarde.

![Nueva entrada](assets/06b_nueva_entrada.png)

**Importante:** toda entrada debe indicar la ubicación física de recepción.

## 6. INVENTARIO, UBICACIONES Y MOVIMIENTOS

### CREAR UNA UBICACIÓN

1. Abra INVENTARIO > EXISTENCIAS y seleccione la sucursal.
2. En UBICACIONES seleccione NUEVA UBICACIÓN.
3. Registre código, nombre y descripción.
4. Marque ES PREDETERMINADA solo para la ubicación habitual.

### ASIGNAR UN PRODUCTO EXISTENTE

Use AJUSTES para establecer el saldo físico inicial o corregirlo, indicando ubicación, nueva cantidad, costo y motivo. Use TRASLADOS cuando el producto ya tiene saldo en otra ubicación.

![Ajustes](assets/26_ajustes_inventario.png)

### TRASLADAR

1. Seleccione sucursal/ubicación de origen y destino.
2. Busque el producto y revise la existencia de la sucursal de origen. El sistema valida el saldo de la ubicación al confirmar.
3. Ingrese la cantidad en la unidad indicada y agregue observaciones. Los productos con unidad base mL se trasladan en mililitros.
4. Confirme y verifique ambos saldos.

![Traslados](assets/27_traslados.png)

## 7. AGENDA

Configure una agenda, servicios y horarios. Comparta el enlace público autorizado. Gestione cada cita como PENDIENTE, CONFIRMADA, FINALIZADA o CANCELADA.

![Agenda](assets/03_agenda_citas.png)

## 8. VEHÍCULOS Y ÓRDENES DE SERVICIO

El VIN o chasis de 17 caracteres es el identificador principal. Abra TALLER > EXPEDIENTES para gestionar las órdenes de su punto asignado. Seleccione la orden a la izquierda y utilice las pestañas INGRESO, DIAGNÓSTICO, TRABAJOS Y REPUESTOS y CIERRE Y FACTURA.

### CREAR Y COMPLETAR UN EXPEDIENTE

1. Seleccione NUEVO INGRESO. Verifique fecha y hora, seleccione el cliente y asigne un técnico activo de su punto. Registre VIN de 17 caracteres sin I, O ni Q, motor alfanumérico, marca, modelo, año, kilometraje, tipo, origen, estado visual, fotografías y firma del cliente. Use un kilometraje igual o mayor al último del vehículo. La placa se puede omitir a 0 km o cuando el VIN ya tiene placa registrada. La fecha prometida es opcional. La nueva orden recibe un consecutivo por punto y año de ingreso, como P7-2026-000001.
2. En DIAGNÓSTICO registre el problema informado, la conclusión técnica y la aprobación del cliente. El sistema conserva fecha y responsable.
3. En TRABAJOS Y REPUESTOS, busque un servicio, confirme quién lo ejecutará y revise el precio, el IVA, el tiempo estimado y el tipo de servicio. Pulse INICIAR al comenzar, PAUSAR con motivo si hay una interrupción, REANUDAR al retomar y FINALIZAR al concluir. El tiempo real suma los intervalos trabajados. Las líneas anteriores con horas manuales pueden finalizar con ese valor.
4. En la misma pestaña, busque los repuestos e insumos e indique cantidad, tipo de línea y tipo de servicio. Revise el pagador y confirme el consumo. Kassa descuenta inventario y vincula el movimiento a la orden.
5. En CIERRE Y FACTURA revise el diagnóstico, los trabajos, impuestos, repuestos y total estimado. Complete el checklist, registre el usuario que recibe y finalice la orden.
6. Seleccione el medio de pago y genere la factura. El sistema factura una sola vez los trabajos y repuestos cobrables y deja la orden CERRADA.

Las órdenes finalizadas, cerradas o anuladas quedan en modo consulta. La trazabilidad al final del expediente muestra cada cambio de estado, fecha, responsable y nota.

Con un usuario administrador, abra REGLAS DE PAGADOR en EXPEDIENTES. Elija el tipo de servicio, asigne el pagador para mano de obra y para repuestos e insumos y pulse GUARDAR REGLA. Use SUMA A LA FACTURA DEL CLIENTE solo para cargos a su nombre. Las líneas a cargo de fábrica o internas quedan fuera de la factura.

![Reglas de pagador](assets/12a_reglas_pagador.png)

![Pestaña de ingreso](assets/10_ingreso_vehiculos.png)

![Pestaña de diagnóstico](assets/11_diagnostico.png)

![Pestaña de trabajos](assets/12_trabajos_servicios.png)

![Motivo de pausa del cronómetro](assets/12b_cronometro_pausa.png)

![Pestaña de repuestos](assets/13_repuestos_insumos.png)

![Pestaña de cierre y factura](assets/14_cierre_entrega.png)

## 9. ALISTAMIENTOS

Registre referencia, sucursal, cliente, ejecutor, VIN, motor, placa, marca, modelo, año y kilometraje. Indique si abre garantía, documente hallazgos, revisiones, observaciones y consumos.

![Alistamiento](assets/08_alistamientos.png)

## 10. GARANTÍAS DEL FABRICANTE

1. Seleccione vehículo, tipo de garantía y punto de detección.
2. Asocie orden, fecha de falla y kilometraje.
3. Registre causa, modo de falla, pieza causante y reemplazos.
4. Registre autorización y radicación.
5. Actualice aprobación o rechazo y valores reconocidos.
6. Registre factura y pago del fabricante.

![Garantías](assets/15b_nueva_garantia.png)

## 11. REPORTES

Seleccione el reporte, rango de fechas y filtros. Genere y revise los resultados.

Para TALLER OPERATIVO, seleccione período y fecha de corte y use los filtros de punto, marca, modelo, técnico y tipo de orden. Pulse GENERAR para revisar entradas, órdenes abiertas y vencidas, antigüedad, puntualidad y estadía. Use DESCARGAR EXCEL para guardar el mismo resultado en las hojas Resumen y Órdenes. El informe usa la hora de Colombia e identifica inconsistencias en las fechas. Los tickets netos siguen pendientes.

![Reportes](assets/32_reportes.png)

Para INDICADORES DE TÉCNICOS, seleccione hasta 93 días en hora de Colombia. Puede filtrar por punto, técnico, marca, modelo y tipo de orden. Pulse GENERAR INFORME. Utilización divide las horas trabajadas entre las disponibles. Eficiencia divide las horas facturadas entre las trabajadas. Productividad divide las horas facturadas entre las disponibles.

Las horas disponibles salen de turnos y ausencias. Las trabajadas salen de tramos cerrados del cronómetro, sin pausas. Las facturadas reflejan el tiempo estándar registrado para trabajos terminados de cliente o fábrica. Las horas manuales se muestran aparte. Los filtros de marca, modelo y tipo de orden se aplican al trabajo y mantienen toda la jornada del punto como base. Revise los avisos cuando una tasa aparezca como SIN BASE.

![Indicadores de técnicos](assets/32a_indicadores_tecnicos.png)

En el detalle por orden, consulte el número de OT, el técnico, sus horas y los avisos de datos faltantes. Use DESCARGAR EXCEL para guardar el resumen, los datos por técnico y todas las órdenes del resultado con los filtros de la última consulta generada. Kassa calcula los totales antes de redondear las horas de cada fila.

![Detalle por orden y técnico](assets/32b_detalle_indicadores_tecnicos.png)

Para CAPACIDAD DEL TALLER, elija un punto y un período de hasta 93 días. Agregue los tipos de servicio con la cantidad esperada y el tiempo estándar en horas. Revise la utilización objetivo y las bahías por técnico y pulse CALCULAR CAPACIDAD.

La demanda suma cantidad por horas estándar de cada fila. Kassa calcula la jornada neta promedio de los técnicos programados y la multiplica por la utilización objetivo. Divide la demanda entre esas horas efectivas para obtener los técnicos equivalentes. Aplica el factor de bahías al equivalente de técnicos y redondea hacia arriba ambos resultados para mostrar los recursos necesarios.

Ante un resultado SIN BASE, revise turnos y ausencias del punto. La concentración usa las órdenes ingresadas en el período, excluye las anuladas y muestra qué parte corresponde al técnico principal con más órdenes. Descargue el escenario y sus datos en Excel mediante DESCARGAR EXCEL.

![Escenario de capacidad del taller](assets/32c_capacidad_taller.png)

En el ejemplo, 99 h de demanda y 40 h disponibles en promedio por técnico, con una meta de utilización del 85 % y 1,5 bahías por técnico, dan una necesidad de 3 técnicos y 5 bahías.

![Disponibilidad y órdenes del punto](assets/32d_capacidad_detalle.png)

### UTILIDAD BRUTA DE POSVENTA

1. Abra REPORTES y seleccione UTILIDAD BRUTA. Elija un punto o el consolidado autorizado y un período de hasta 93 días en hora de Colombia.
2. Puede filtrar por marca, modelo, tipo de orden y técnico de cabecera. Modelo, tipo y técnico se basan en la OT vinculada. Marca toma la del artículo en mercancía y la del vehículo en mano de obra de taller.
3. Genere el informe. Revise la venta neta, costo histórico, utilidad y margen de repuestos, lubricantes, accesorios e insumos. Kassa excluye las motos y presenta la mano de obra del cliente y de fábrica por separado.
4. Revise DOCUMENTOS cuando aparezca PENDIENTE DE DATOS. El detalle identifica el documento, la OT cuando corresponde y el dato por verificar. DESCARGAR EXCEL incluye todas las líneas de la última consulta y las hojas Resumen, Puntos, Corrientes y Documentos.

La venta se presenta sin los impuestos registrados en la línea. Las devoluciones y notas crédito aplicadas restan ingreso en su propia fecha. La devolución con reintegro de inventario revierte también el costo histórico. Para la mano de obra de fábrica, Kassa usa la tarifa vigente al realizar la revisión y la fecha confirmada de reconocimiento.

![Informe de utilidad bruta con datos ficticios](assets/32e_utilidad_bruta.png)

![Corrientes y detalle por documento](assets/32f_detalle_utilidad_bruta.png)

### ABSORCIÓN DE POSVENTA

1. Con un usuario administrador y permiso de reportes, abra REPORTES y seleccione ABSORCIÓN DE POSVENTA. Elija el mes y el punto o todos los puntos.
2. Pulse DESCARGAR PLANTILLA CSV. Mantenga el NIT y los encabezados. Agregue las filas GASTO del ERP con fecha en formato AAAA-MM-DD, centro de costo, área, cuenta, documento, línea, importe neto en COP y estado APLICADO o ERROR. Use POSVENTA, VENTAS, ADMINISTRACION o CARTERA en el campo de área.
3. En las filas CIERRE, indique SI o NO para ventas completas, servicio completo y gastos completos. Para cada gasto completo, escriba el total de control de las líneas APLICADO antes de las exclusiones. Para gastos sin centro complete la fila de cierre sin punto, con total cero si corresponde. Conserve el archivo separado por punto y coma y use importes sin separadores de miles.
4. Adjunte el CSV y genere el informe. Compare la fase 1 sobre gasto de posventa, la fase 2 sobre gasto de posventa más ventas y la fase 3 sobre las cuatro áreas. Una tasa desde el 100 % indica que la utilidad bruta cubre los gastos de esa fase.
5. Consulte las incidencias si falta alguna fuente o el total de control no coincide. DESCARGAR EXCEL incluye las fases, el desglose de gastos, la cobertura y los criterios. Conserve el CSV del ERP para repetir la consulta.

![Absorción consolidada y por punto con datos ficticios](assets/32g_absorcion_posventa.png)

## 12. CONTROLES DIARIOS

- Inicio: confirmar empresa/sucursal, abrir caja, revisar citas, órdenes e inventario bajo.
- Cierre: actualizar órdenes, validar movimientos con soporte, conciliar y cerrar caja, cerrar sesión.
- Ingreso rechazado: revise el mensaje mostrado y valide cliente, VIN, marca/modelo, sucursal, combustible y firma.
- Soporte: informe usuario, empresa, sucursal, fecha/hora, módulo, documento y pasos; nunca adjunte contraseñas.
