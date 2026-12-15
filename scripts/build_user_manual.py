from __future__ import annotations

from datetime import date
from pathlib import Path

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.style import WD_STYLE_TYPE
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor


ROOT = Path(__file__).resolve().parents[1]
MANUAL_DIR = ROOT / "Documentation" / "Manual"
ASSETS_DIR = MANUAL_DIR / "assets"
DOCX_PATH = MANUAL_DIR / "Manual_Usuario_Kassa.docx"
MD_PATH = MANUAL_DIR / "MANUAL_USUARIO_KASSA.md"
LOGO_PATH = ROOT / "TPV.Frontend" / "src" / "assets" / "Logo.png"

BLUE = "2563EB"
DARK = "1F2937"
MID = "475569"
LIGHT = "E8EEF5"
PALE = "F8FAFC"
WHITE = "FFFFFF"


def set_cell_shading(cell, fill: str) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = tc_pr.find(qn("w:shd"))
    if shd is None:
        shd = OxmlElement("w:shd")
        tc_pr.append(shd)
    shd.set(qn("w:fill"), fill)


def set_cell_margins(cell, top=80, start=120, bottom=80, end=120) -> None:
    tc_pr = cell._tc.get_or_add_tcPr()
    tc_mar = tc_pr.first_child_found_in("w:tcMar")
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for margin, value in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        node = tc_mar.find(qn(f"w:{margin}"))
        if node is None:
            node = OxmlElement(f"w:{margin}")
            tc_mar.append(node)
        node.set(qn("w:w"), str(value))
        node.set(qn("w:type"), "dxa")


def set_repeat_table_header(row) -> None:
    tr_pr = row._tr.get_or_add_trPr()
    tbl_header = OxmlElement("w:tblHeader")
    tbl_header.set(qn("w:val"), "true")
    tr_pr.append(tbl_header)


def set_repeat_header_text(paragraph, text: str) -> None:
    paragraph.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    run = paragraph.add_run(text)
    run.font.name = "Calibri"
    run.font.size = Pt(8)
    run.font.color.rgb = RGBColor.from_string(MID)


def add_page_number(paragraph) -> None:
    paragraph.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    run = paragraph.add_run("Página ")
    run.font.size = Pt(8)
    run.font.color.rgb = RGBColor.from_string(MID)
    begin = OxmlElement("w:fldChar")
    begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = " PAGE "
    end = OxmlElement("w:fldChar")
    end.set(qn("w:fldCharType"), "end")
    run._r.extend([begin, instr, end])


def keep_paragraph(paragraph) -> None:
    p_pr = paragraph._p.get_or_add_pPr()
    keep_next = OxmlElement("w:keepNext")
    keep_next.set(qn("w:val"), "1")
    p_pr.append(keep_next)


def configure_document(doc: Document) -> None:
    section = doc.sections[0]
    section.top_margin = Inches(0.8)
    section.bottom_margin = Inches(0.7)
    section.left_margin = Inches(0.8)
    section.right_margin = Inches(0.8)
    section.header_distance = Inches(0.35)
    section.footer_distance = Inches(0.35)

    normal = doc.styles["Normal"]
    normal.font.name = "Calibri"
    normal.font.size = Pt(10.5)
    normal.font.color.rgb = RGBColor.from_string(DARK)
    normal.paragraph_format.space_after = Pt(6)
    normal.paragraph_format.line_spacing = 1.15

    for name, size, before, after, color in (
        ("Title", 28, 0, 14, DARK),
        ("Subtitle", 13, 0, 8, MID),
        ("Heading 1", 17, 18, 9, BLUE),
        ("Heading 2", 13, 14, 7, BLUE),
        ("Heading 3", 11.5, 10, 5, DARK),
    ):
        style = doc.styles[name]
        style.font.name = "Calibri"
        style.font.size = Pt(size)
        style.font.color.rgb = RGBColor.from_string(color)
        style.font.bold = name != "Subtitle"
        style.paragraph_format.space_before = Pt(before)
        style.paragraph_format.space_after = Pt(after)
        style.paragraph_format.keep_with_next = True

    if "Figure Caption" not in [style.name for style in doc.styles]:
        caption = doc.styles.add_style("Figure Caption", WD_STYLE_TYPE.PARAGRAPH)
    else:
        caption = doc.styles["Figure Caption"]
    caption.font.name = "Calibri"
    caption.font.size = Pt(8.5)
    caption.font.italic = True
    caption.font.color.rgb = RGBColor.from_string(MID)
    caption.paragraph_format.space_before = Pt(3)
    caption.paragraph_format.space_after = Pt(8)
    caption.paragraph_format.keep_with_next = False

    set_repeat_header_text(section.header.paragraphs[0], "KASSA · MANUAL DEL USUARIO FINAL")
    add_page_number(section.footer.paragraphs[0])


def add_title(doc: Document, title: str, level: int = 1) -> None:
    paragraph = doc.add_heading(title.upper(), level=level)
    paragraph.paragraph_format.keep_with_next = True


def add_bullet(doc: Document, text: str) -> None:
    p = doc.add_paragraph(style="List Bullet")
    p.paragraph_format.left_indent = Inches(0.3)
    p.paragraph_format.first_line_indent = Inches(-0.18)
    p.paragraph_format.space_after = Pt(4)
    p.add_run(text)


def add_step(doc: Document, number: int, text: str) -> None:
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Inches(0.38)
    p.paragraph_format.first_line_indent = Inches(-0.38)
    p.paragraph_format.space_after = Pt(4)
    marker = p.add_run(f"{number}. ")
    marker.bold = True
    marker.font.color.rgb = RGBColor.from_string(BLUE)
    p.add_run(text)


def add_note(doc: Document, label: str, text: str) -> None:
    table = doc.add_table(rows=1, cols=1)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False
    table.columns[0].width = Inches(6.65)
    cell = table.cell(0, 0)
    set_cell_shading(cell, PALE)
    set_cell_margins(cell, 110, 150, 110, 150)
    p = cell.paragraphs[0]
    run = p.add_run(f"{label.upper()}: ")
    run.bold = True
    run.font.color.rgb = RGBColor.from_string(BLUE)
    p.add_run(text)
    doc.add_paragraph().paragraph_format.space_after = Pt(0)


def add_figure(doc: Document, filename: str, caption: str, width: float | None = None) -> None:
    image_path = ASSETS_DIR / filename
    if not image_path.exists():
        raise FileNotFoundError(image_path)
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.keep_together = True
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.space_before = Pt(3)
    p.paragraph_format.space_after = Pt(0)
    if width is None:
        width = 6.55 if filename not in {"19b_nuevo_cliente.png", "20b_nuevo_proveedor.png"} else 3.75
    p.add_run().add_picture(str(image_path), width=Inches(width))
    caption_p = doc.add_paragraph(caption, style="Figure Caption")
    caption_p.alignment = WD_ALIGN_PARAGRAPH.CENTER


def add_procedure(doc: Document, title: str, steps: list[str], note: str | None = None) -> None:
    add_title(doc, title, 2)
    for index, step in enumerate(steps, 1):
        add_step(doc, index, step)
    if note:
        add_note(doc, "Importante", note)


def add_section_break(doc: Document, title: str, intro: str) -> None:
    doc.add_page_break()
    add_title(doc, title, 1)
    doc.add_paragraph(intro)


def add_quick_table(doc: Document, headers: list[str], rows: list[list[str]], widths: list[float]) -> None:
    table = doc.add_table(rows=1, cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False
    table.style = "Table Grid"
    for idx, header in enumerate(headers):
        cell = table.rows[0].cells[idx]
        cell.width = Inches(widths[idx])
        set_cell_shading(cell, LIGHT)
        set_cell_margins(cell)
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        run = cell.paragraphs[0].add_run(header)
        run.bold = True
        run.font.color.rgb = RGBColor.from_string(DARK)
    set_repeat_table_header(table.rows[0])
    for row_index, values in enumerate(rows):
        row = table.add_row()
        for idx, value in enumerate(values):
            cell = row.cells[idx]
            cell.width = Inches(widths[idx])
            set_cell_margins(cell)
            if row_index % 2:
                set_cell_shading(cell, PALE)
            cell.paragraphs[0].add_run(value)
    doc.add_paragraph()


def build_docx() -> None:
    doc = Document()
    configure_document(doc)

    cover = doc.add_paragraph()
    cover.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cover.paragraph_format.space_before = Pt(35)
    cover.add_run().add_picture(str(LOGO_PATH), width=Inches(2.2))
    title = doc.add_paragraph("MANUAL DEL USUARIO FINAL", style="Title")
    title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    subtitle = doc.add_paragraph("Operación comercial, inventario y posventa", style="Subtitle")
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    version = doc.add_paragraph("Actualizado el 15 de diciembre de 2026")
    version.alignment = WD_ALIGN_PARAGRAPH.CENTER
    version.paragraph_format.space_before = Pt(22)
    add_note(doc, "Alcance", "Guía de uso para administradores, cajeros, asesores, personal de inventario y equipo de taller. Las capturas usan datos ficticios o anonimizados.")

    doc.add_page_break()
    add_title(doc, "Contenido y convenciones", 1)
    doc.add_paragraph("Este manual explica los flujos habituales de Kassa en el orden recomendado de operación. Los nombres de botones, campos y opciones se muestran en mayúsculas para coincidir con la interfaz.")
    add_quick_table(
        doc,
        ["Símbolo", "Significado"],
        [
            ["IMPORTANTE", "Condición que debe verificarse antes de continuar."],
            ["RESULTADO", "Estado esperado al terminar el procedimiento."],
            ["PERMISO", "La opción puede depender del rol asignado al usuario."],
        ],
        [1.4, 5.1],
    )
    add_title(doc, "Mapa del sistema", 2)
    for item in (
        "OPERACIONES: punto de venta, agenda, cotizaciones, historial de ventas y entradas de mercancía.",
        "TALLER: control operativo, expedientes, alistamientos, vehículos y garantías.",
        "INVENTARIO: existencias por ubicación, ajustes y traslados.",
        "CATÁLOGOS: productos, categorías, marcas/modelos, clientes, proveedores, servicios, técnicos, jefes de taller y sucursales.",
        "ADMINISTRACIÓN Y REPORTES: empresas, usuarios, roles, permisos e informes.",
    ):
        add_bullet(doc, item)

    add_section_break(doc, "1. Acceso y navegación", "El acceso requiere un usuario activo. Las opciones visibles dependen de los permisos configurados para su rol.")
    add_figure(doc, "00_login.png", "Figura 1. Pantalla de inicio de sesión.")
    add_procedure(doc, "Iniciar sesión", [
        "Abra https://www.kassapp.com/ en el navegador.",
        "Escriba su correo en USUARIO y su clave en CONTRASEÑA.",
        "Seleccione INICIAR SESIÓN.",
        "Compruebe que el panel principal muestre la empresa y la sucursal correctas.",
    ], "No comparta la contraseña. Solicite al administrador el restablecimiento cuando no pueda ingresar.")
    add_figure(doc, "01_dashboard.png", "Figura 2. Panel principal con indicadores y accesos rápidos.")
    add_procedure(doc, "Usar el panel principal", [
        "Revise los indicadores de ventas, órdenes activas, inventario bajo y clientes nuevos.",
        "Use BUSCAR EN EL MENÚ para encontrar rápidamente una opción por su nombre.",
        "Contraiga el menú en escritorio para ampliar el área de trabajo; los iconos conservan el acceso y muestran su nombre al pasar el puntero.",
        "Use los accesos frecuentes para iniciar una venta, cotización, cita, expediente o consulta de inventario.",
        "En escritorio puede iniciar una NUEVA VENTA desde el encabezado superior.",
        "Al terminar la jornada, abra el menú del usuario y cierre la sesión.",
    ])

    add_section_break(doc, "2. Configuración inicial", "Estas tareas corresponden normalmente al administrador. Deben completarse antes de operar ventas, inventario o taller.")
    add_figure(doc, "29_empresas.png", "Figura 3. Administración de empresas.")
    add_procedure(doc, "Registrar o actualizar la empresa", [
        "Abra ADMINISTRACIÓN > EMPRESAS.",
        "Seleccione NUEVA EMPRESA o EDITE la empresa existente.",
        "Registre RAZÓN SOCIAL, NIT y demás datos de contacto.",
        "Guarde y confirme que la empresa aparezca activa.",
    ])
    add_figure(doc, "24_sucursales.png", "Figura 4. Catálogo de sucursales, que actúan como bodegas.")
    add_procedure(doc, "Crear una sucursal", [
        "Abra CATÁLOGOS > SUCURSALES y seleccione NUEVA SUCURSAL.",
        "Registre nombre, dirección, teléfono, correo, departamento y ciudad.",
        "Confirme la empresa. Si administra varias empresas, selecciónela al crear el punto.",
        "Ingrese el código de CENTRO DE COSTO, elija TIPO DE TALLER PROPIO o TERCERIZADO y confirme el ESTADO.",
        "Asigne la MARCA PRINCIPAL y, cuando aplique, el JEFE DE TALLER.",
        "Guarde y despliegue UBICACIONES DE BODEGA para consultar las zonas registradas. Cree nuevas ubicaciones desde INVENTARIO.",
    ], "Una sucursal inactiva conserva su información y sus ubicaciones. No admite nuevos ingresos de taller.")
    add_figure(doc, "24a_editar_sucursal.png", "Empresa, centro de costo, tipo de taller y estado del punto.")
    add_figure(doc, "30_usuarios.png", "Figura 5. Administración de usuarios.")
    add_procedure(doc, "Crear un usuario", [
        "Abra ADMINISTRACIÓN > USUARIOS y seleccione NUEVO USUARIO.",
        "Registre correo, nombres, apellidos y contraseña inicial.",
        "Asigne la EMPRESA, la SUCURSAL y un ROL.",
        "Guarde e indique al usuario que cambie su clave según la política interna.",
    ])
    add_figure(doc, "31_roles_permisos.png", "Figura 6. Roles y permisos del sistema.")
    add_procedure(doc, "Configurar un rol", [
        "Abra ADMINISTRACIÓN > ROLES Y PERMISOS.",
        "Cree un rol o seleccione uno existente.",
        "Marque únicamente los permisos que requiere esa función.",
        "Guarde y verifique el acceso con un usuario de prueba del mismo rol.",
    ], "Aplique el principio de mínimo privilegio. Reserve empresas, usuarios, roles y anulaciones para personal autorizado.")

    add_section_break(doc, "3. Catálogos maestros", "Los catálogos evitan registros duplicados y alimentan los documentos comerciales, el inventario y la trazabilidad de posventa.")
    add_figure(doc, "17_categorias.png", "Figura 7. Categorías y clasificación de artículos.")
    add_procedure(doc, "Crear categorías", [
        "Abra CATÁLOGOS > CATEGORÍAS.",
        "Seleccione NUEVA CATEGORÍA.",
        "Registre el nombre y, si aplica, la categoría superior.",
        "Guarde y use la clasificación de forma consistente en productos y reportes.",
    ])
    add_figure(doc, "18_marcas_modelos.png", "Figura 8. Maestros formales de marcas y modelos.")
    add_procedure(doc, "Registrar marcas y modelos", [
        "Abra CATÁLOGOS > MARCAS Y MODELOS.",
        "Cree primero la MARCA.",
        "En MODELOS, seleccione la marca y cree o edite la ficha. Complete año modelo, cilindraje en cc, alimentación y alias cuando se conozcan.",
        "Guarde. Busque por nombre, código o alias para encontrar el modelo.",
        "Use estos registros al crear vehículos, productos y aplicabilidades.",
    ], "La marca pertenece al vehículo, artículo o documento. No debe deducirse únicamente por la sucursal.")
    add_figure(doc, "16b_nuevo_producto.png", "Figura 9. Formulario avanzado de producto y sus pestañas.", 6.35)
    add_procedure(doc, "Crear un producto o servicio", [
        "Abra CATÁLOGOS > PRODUCTOS y seleccione NUEVO PRODUCTO.",
        "En CARACTERÍSTICAS seleccione PRODUCTO o SERVICIO y registre SKU, código de barras, nombre, descripción, categoría y marca.",
        "Defina UNIDAD BASE, UNIDAD DE COMPRA y UNIDAD DE VENTA, junto con sus factores de conversión. Active FRACCIONADO cuando admita cantidades decimales.",
        "Complete PRECIOS e IMPUESTOS.",
        "En CATÁLOGO indique fabricante, referencia oficial y origen: ORIGINAL, HOMÓLOGO o GENÉRICO.",
        "En APLICABILIDAD vincule los modelos de vehículo compatibles.",
        "En REFERENCIAS registre equivalencias y sustituciones.",
        "En KIT Y REPOSICIÓN agregue componentes, mínimos, máximos, punto de pedido y tiempo de abastecimiento.",
        "Guarde y confirme que el producto pueda encontrarse por nombre, SKU o código de barras.",
    ])
    add_figure(doc, "19b_nuevo_cliente.png", "Figura 10. Registro de cliente natural o jurídico.")
    add_procedure(doc, "Crear un cliente", [
        "Abra CATÁLOGOS > CLIENTES y seleccione NUEVO CLIENTE.",
        "Elija NATURAL o JURÍDICA.",
        "Seleccione el código de identificación. Para NIT, capture el número y el DV en sus campos respectivos.",
        "Para persona natural, complete nombres y apellidos por separado. Para jurídica, registre la razón social.",
        "Seleccione departamento y municipio. El selector muestra el código DANE junto al nombre.",
        "En el generador elija URBANA para nomenclatura y barrio, o RURAL para corregimiento, vereda y finca. Revise la vista previa y pulse USAR DIRECCIÓN.",
        "Guarde y confirme que no exista otro cliente con la misma identificación.",
    ], "Si edita un cliente y conserva su dirección, el sistema mantiene el texto guardado.")
    add_figure(doc, "19c_nit_cliente.png", "NIT, DV y código DANE del municipio.", width=3.75)
    add_figure(doc, "19d_direccion_rural.png", "Generador de dirección rural.", width=5.10)
    add_figure(doc, "20b_nuevo_proveedor.png", "Figura 11. Registro de proveedor oficial o tercero.")
    add_procedure(doc, "Crear un proveedor", [
        "Abra CATÁLOGOS > PROVEEDORES y seleccione NUEVO PROVEEDOR.",
        "Elija NATURAL o JURÍDICA y registre la identificación.",
        "Seleccione TERCERO u OFICIAL. Si es OFICIAL, asigne la MARCA OFICIAL correspondiente.",
        "Complete nombre, contacto, teléfono, correo y dirección.",
        "Guarde el proveedor.",
    ])
    add_figure(doc, "21_servicios_moto.png", "Figura 12. Catálogo de servicios de motocicleta.")
    add_procedure(doc, "Mantener servicios y personal de taller", [
        "Abra SERVICIOS MOTO. El sistema presenta diez servicios predeterminados para iniciar la operación.",
        "Revise nombre, descripción, tiempo estimado, precio fijo antes de IVA, porcentaje de IVA y orden de visualización.",
        "Cree servicios adicionales para los trabajos propios del taller y defina su precio e impuesto.",
        "Abra TÉCNICOS y registre el personal que ejecuta trabajos.",
        "Abra JEFES DE TALLER y registre responsables; luego asígnelos a las sucursales.",
    ])
    add_figure(doc, "22_tecnicos.png", "Figura 13. Catálogo de técnicos.")
    add_figure(doc, "22a_turnos_ausencias.png", "Jornada programada, ausencias y horas disponibles por técnico.")
    add_procedure(doc, "Programar turnos y consultar disponibilidad", [
        "Abra CATÁLOGOS > TÉCNICOS > TURNOS Y AUSENCIAS. Elija PUNTO DE SERVICIO, DESDE y HASTA y pulse CONSULTAR. Puede filtrar por técnico.",
        "Pulse NUEVO TURNO y seleccione el técnico y el inicio y fin en hora de Colombia. Registre bloques separados si la jornada tiene un descanso. Para un turno nocturno, use la fecha del día siguiente para el fin.",
        "Para repetir el turno, active REPETIR POR DÍAS DE LA SEMANA, marque los días de inicio y elija la fecha en REPETIR HASTA. Guarde los turnos.",
        "Pulse NUEVA AUSENCIA y registre su categoría y fechas. La categoría es suficiente para el cálculo.",
        "Consulte las horas programadas, descontadas y disponibles. Use EDITAR para corregir un registro o ANULAR para retirarlo del cálculo.",
    ], "Solo se descuentan ausencias que coinciden con un turno del mismo punto. Un técnico sin turno programado aparece sin jornada.")
    add_figure(doc, "22b_programar_turno.png", "Configuración de un turno nocturno que se repite entre semana.", width=4.15)

    add_section_break(doc, "4. Caja, ventas y cotizaciones", "La secuencia diaria recomendada es abrir caja, vender o cotizar, gestionar ajustes autorizados y cerrar caja.")
    add_figure(doc, "28_caja.png", "Figura 14. Apertura y cierre de caja.")
    add_procedure(doc, "Abrir caja", [
        "Abra CAJA.",
        "Compruebe que no exista una sesión activa para su usuario y sucursal.",
        "Cuente el efectivo inicial y regístrelo en SALDO INICIAL.",
        "Seleccione ABRIR CAJA.",
    ])
    add_figure(doc, "02_punto_venta.png", "Figura 15. Punto de venta.")
    add_procedure(doc, "Registrar una venta", [
        "Abra OPERACIONES > PUNTO DE VENTA.",
        "Busque el cliente y selecciónelo. Créelo desde CLIENTES si aún no existe.",
        "Busque cada producto por nombre, SKU o código de barras y agréguelo al carrito.",
        "Revise cantidades, precios, descuentos, impuestos y total.",
        "Seleccione PAGAR y elija EFECTIVO, TARJETA o TRANSFERENCIA.",
        "Si el cliente tiene saldo a favor, escriba el valor que desea utilizar o seleccione USAR SALDO. El sistema descuenta ese anticipo del valor pendiente por recibir.",
        "Registre el MONTO RECIBIDO. Si supera el total pendiente, active GUARDAR EXCEDENTE COMO ANTICIPO para conservarlo a favor del cliente; si no lo activa, el excedente se calcula como cambio.",
        "Confirme el pago y entregue o imprima el comprobante. Revise dinero recibido, anticipo aplicado o creado, cambio y nuevo saldo.",
    ], "No confirme el pago hasta validar cliente, productos, cantidades, impuestos y medio de pago.")
    add_procedure(doc, "Consultar anticipos de clientes", [
        "Abra OPERACIONES > ANTICIPOS DE CLIENTES.",
        "Busque por nombre o identificación y seleccione el cliente.",
        "Revise el SALDO DISPONIBLE y cada movimiento: RECIBIDO aumenta el saldo y APLICADO lo disminuye.",
        "Use la factura, referencia, sucursal, fecha y forma de pago para auditar el origen o la aplicación.",
    ], "Las cuentas con saldo cero permanecen disponibles. Los movimientos se generan al confirmar ventas y no se editan ni se borran desde esta consulta.")
    add_figure(doc, "04_cotizaciones.png", "Figura 16. Creación y consulta de cotizaciones.")
    add_procedure(doc, "Crear una cotización", [
        "Abra OPERACIONES > COTIZACIONES.",
        "Registre nombre, teléfono y correo del solicitante.",
        "Busque y agregue los productos o servicios. Cuando el artículo tenga porcentaje de utilidad, el sistema propone el precio calculado desde el costo de inventario; ajuste cantidades y precios únicamente cuando esté autorizado.",
        "Revise totales y seleccione GUARDAR.",
        "Genere el PDF para entregar al cliente.",
    ], "La cotización no reserva ni descuenta inventario.")
    add_procedure(doc, "Facturar una cotización por entregas", [
        "En la confirmación de la cotización seleccione CONVERTIR EN VENTA. Para retomar una anterior, abra REPORTES > COTIZACIONES EMITIDAS y use la acción FACTURAR PENDIENTES.",
        "Seleccione o cree el cliente. La primera factura deja ese cliente asociado a la cotización para las entregas posteriores.",
        "El punto de venta carga únicamente los artículos pendientes que tienen existencia en la sucursal. Ajuste la cantidad a lo que realmente entregará.",
        "Confirme el pago. La factura muestra la COTIZACIÓN ORIGEN y el inventario descuenta solamente las unidades entregadas.",
        "Si el cliente paga también mercancía pendiente, active GUARDAR EXCEDENTE COMO ANTICIPO para conservar ese dinero a su favor.",
        "Cuando llegue el saldo, regrese a la misma cotización, seleccione FACTURAR PENDIENTES y aplique el anticipo disponible.",
    ], "Ejemplo: cotice 10, facture y entregue 8, y conserve como anticipo el valor de 2. La cotización queda PARCIAL hasta facturar las 2 unidades restantes.")
    add_figure(doc, "05_historial_ventas.png", "Figura 17. Historial de ventas y ajustes.")
    add_procedure(doc, "Consultar ventas, devoluciones y notas crédito", [
        "Abra OPERACIONES > HISTORIAL DE VENTAS y aplique los filtros disponibles.",
        "Abra el detalle de la venta y confirme productos, cantidades, costos y medios de pago.",
        "Para devolver mercancía, seleccione DEVOLUCIÓN CON INVENTARIO, indique motivo y cantidades.",
        "Para un ajuste financiero sin retorno físico, seleccione NOTA CRÉDITO SIN INVENTARIO.",
        "Revise el saldo parcial y confirme el ajuste autorizado.",
    ], "Las devoluciones y notas crédito afectan trazabilidad contable. Deben llevar motivo y autorización interna.")
    add_procedure(doc, "Cerrar caja", [
        "Regrese a CAJA al finalizar el turno.",
        "Compare total vendido, saldo esperado y comprobantes por medio de pago.",
        "Cuente el efectivo real y regístrelo como SALDO FINAL.",
        "Seleccione CERRAR CAJA y documente cualquier diferencia según el procedimiento interno.",
    ])

    add_section_break(doc, "5. Entradas de mercancía", "Una entrada registra la recepción efectiva de artículos y los ubica físicamente dentro de la sucursal elegida.")
    add_figure(doc, "06_entradas_mercancia.png", "Figura 18. Consulta de entradas de mercancía.")
    add_procedure(doc, "Consultar entradas", [
        "Abra OPERACIONES > ENTRADAS DE MERCANCÍA.",
        "Use los filtros para localizar la recepción por proveedor, documento o fecha.",
        "Abra el detalle para verificar artículos, unidades, costos, impuestos, ubicación y documento de origen.",
        "Use IMPRIMIR cuando requiera soporte físico.",
    ])
    add_figure(doc, "06b_nueva_entrada.png", "Figura 19. Formulario de nueva entrada con recepción y ubicación.")
    add_procedure(doc, "Registrar una entrada", [
        "Seleccione NUEVA ENTRADA.",
        "Elija PROVEEDOR y registre fecha del documento, fecha de factura, factura o remisión.",
        "Seleccione SUCURSAL y FECHA DE RECEPCIÓN EFECTIVA.",
        "Si existe pedido, registre NÚMERO DE PEDIDO y FECHA DEL PEDIDO.",
        "Seleccione la UBICACIÓN DE RECEPCIÓN dentro de la sucursal.",
        "Busque cada artículo y registre CANTIDAD, UNIDAD EXACTA DE COMPRA, COSTO UNITARIO e IMPUESTO.",
        "Agregue flete e impuesto de flete cuando aplique.",
        "Compare cantidades y costos contra la factura física.",
        "Seleccione GUARDAR ENTRADA y compruebe el movimiento en INVENTARIO.",
    ], "La entrada no debe quedar solamente en la sucursal. Siempre seleccione la ubicación física donde se recibió la mercancía.")

    add_section_break(doc, "6. Inventario, ubicaciones y movimientos", "La sucursal representa la bodega y la ubicación identifica el punto físico donde permanece cada existencia.")
    add_figure(doc, "25_inventario.png", "Figura 20. Inventario por sucursal, ubicación y movimiento.")
    add_procedure(doc, "Crear una ubicación", [
        "Abra INVENTARIO > EXISTENCIAS.",
        "Seleccione la SUCURSAL que funcionará como bodega.",
        "Abra la sección UBICACIONES y seleccione NUEVA UBICACIÓN.",
        "Registre CÓDIGO, NOMBRE y DESCRIPCIÓN; por ejemplo REC, RECEPCIÓN DE MERCANCÍA.",
        "Marque ES PREDETERMINADA solamente para la ubicación que deba proponerse por defecto.",
        "Guarde y repita para estantes, vitrinas, mostrador o zonas de taller.",
    ])
    add_figure(doc, "26_ajustes_inventario.png", "Figura 21. Ajuste de inventario por ubicación.")
    add_procedure(doc, "Asignar o corregir ubicación de un producto existente", [
        "Realice un conteo físico antes de modificar existencias.",
        "Abra INVENTARIO > AJUSTES.",
        "Seleccione SUCURSAL y UBICACIÓN FÍSICA.",
        "Busque el producto y revise la cantidad y el costo actuales.",
        "Registre la NUEVA CANTIDAD y, si corresponde, el NUEVO COSTO.",
        "Escriba un MOTIVO claro y guarde el ajuste.",
    ], "No use ajustes para mover mercancía entre ubicaciones cuando ya existe stock en el origen. Para eso utilice TRASLADOS.")
    add_figure(doc, "27_traslados.png", "Figura 22. Traslado entre sucursales o ubicaciones.")
    add_procedure(doc, "Trasladar mercancía", [
        "Abra INVENTARIO > TRASLADOS.",
        "Seleccione SUCURSAL y UBICACIÓN DE ORIGEN.",
        "Seleccione SUCURSAL y UBICACIÓN DE DESTINO.",
        "Busque el producto y compruebe la existencia de la sucursal de origen. La disponibilidad de la ubicación se valida al confirmar.",
        "Registre la cantidad en la unidad que indica el formulario. Los productos con unidad base mL se trasladan en mililitros.",
        "Agregue observaciones y confirme el traslado.",
        "Verifique que el movimiento descontó el origen y aumentó el destino.",
    ], "Origen y destino deben ser diferentes. El sistema no permite trasladar más cantidad que la disponible.")

    add_section_break(doc, "7. Agenda de citas", "La agenda organiza las solicitudes del taller y permite compartir un enlace público de reserva.")
    add_figure(doc, "03_agenda_citas.png", "Figura 23. Agenda mensual de citas.")
    add_procedure(doc, "Configurar y compartir una agenda", [
        "Abra OPERACIONES > AGENDA.",
        "Cree o seleccione una agenda para la sucursal o equipo correspondiente.",
        "Configure los servicios disponibles y los horarios de atención.",
        "Copie el ENLACE PÚBLICO y compártalo por el canal autorizado.",
    ])
    add_procedure(doc, "Gestionar una cita", [
        "Seleccione el día y la franja de atención.",
        "Registre cliente, servicio, fecha, hora y observaciones.",
        "Guarde la cita con estado PENDIENTE.",
        "Actualícela a CONFIRMADA cuando el cliente acepte.",
        "Al prestar el servicio, márquela FINALIZADA; use CANCELADA cuando no se realizará.",
    ])

    add_section_break(doc, "8. Vehículos y taller", "El expediente de taller reúne ingreso, diagnóstico, trabajos y repuestos, cierre y factura en una sola pantalla. El VIN o chasis de 17 caracteres conecta vehículo, propietario, historial y garantías.")
    add_figure(doc, "09_vehiculos.png", "Figura 24. Maestro de vehículos UIO.")
    add_procedure(doc, "Crear o actualizar un vehículo", [
        "Abra TALLER > VEHÍCULOS UIO.",
        "Busque primero por VIN, placa o motor para evitar duplicados.",
        "Registre el VIN o chasis completo de 17 caracteres.",
        "Complete motor, placa, marca, modelo, año, fecha de venta, propietario actual, sucursal y kilometraje.",
        "Guarde y consulte el historial para revisar visitas, alistamientos y revisiones anteriores.",
    ], "El VIN es el identificador principal del vehículo. Verifíquelo directamente contra el vehículo o documento de propiedad.")
    add_figure(doc, "07_dashboard_taller.png", "Figura 25. Tablero de control del taller.")
    add_procedure(doc, "Controlar el trabajo del taller", [
        "Abra TALLER > CONTROL DE TALLER.",
        "Revise órdenes por estado, carga de técnicos, entregas pendientes y alertas.",
        "Abra EXPEDIENTES, seleccione una orden de su punto asignado y use las pestañas INGRESO, DIAGNÓSTICO, TRABAJOS Y REPUESTOS o CIERRE Y FACTURA.",
        "Priorice órdenes vencidas o con fecha prometida próxima.",
    ])
    add_figure(doc, "10_ingreso_vehiculos.png", "Figura 26. Pestaña de ingreso del expediente.")
    add_procedure(doc, "Etapa 1: recibir el vehículo", [
        "Abra EXPEDIENTE DE TALLER y seleccione NUEVO INGRESO.",
        "Verifique primero la fecha y hora de ingreso, busque o registre el cliente y asigne un técnico activo de la sucursal.",
        "Confirme año, marca y modelo. Ingrese el VIN de 17 caracteres sin I, O ni Q y el número de motor alfanumérico.",
        "Use un kilometraje igual o mayor al último registrado. Si la moto tiene 0 km, puede dejar la placa vacía. Cuando el VIN ya tiene placa registrada, el ingreso puede reutilizarla.",
        "Registre TIPO DE ORDEN, ORIGEN y kilometraje. La fecha de entrega prometida es opcional y puede dejarse vacía.",
        "Documente el estado visual y adjunte fotografías de recepción.",
        "Registre observaciones y obtenga la firma del cliente.",
        "Guarde la orden. El expediente se abrirá en la misma pantalla para continuar.",
        "Tome el consecutivo de la nueva orden. P7-2026-000001 identifica el punto 7, el año de ingreso en Colombia y la primera orden de ese punto en ese año.",
    ])
    add_figure(doc, "11_diagnostico.png", "Figura 27. Pestaña de diagnóstico del expediente.")
    add_procedure(doc, "Etapa 2: diagnosticar", [
        "En el expediente seleccionado, abra DIAGNÓSTICO.",
        "Registre el problema informado y la conclusión técnica.",
        "Indique si el cliente aprobó el diagnóstico y la fecha de aprobación.",
        "Guarde. El sistema conserva la fecha y el responsable del diagnóstico.",
    ])
    add_figure(doc, "12_trabajos_servicios.png", "Figura 28. Pestaña de trabajos y repuestos.")
    add_procedure(doc, "Etapa 3: asignar trabajos", [
        "En el mismo expediente, abra TRABAJOS Y REPUESTOS.",
        "Busque y agregue los servicios aprobados desde el catálogo.",
        "Confirme el TÉCNICO DEL TRABAJO. Por defecto se toma el del ingreso. Puede seleccionar a otro técnico habilitado para ese punto.",
        "Revise tiempo estimado, precio fijo e IVA. Use horas con hasta dos decimales cuando ajuste el estimado.",
        "Seleccione el tipo de servicio. Si la empresa tiene una regla, Kassa muestra el pagador y si la línea suma a la factura. Si falta una regla, elija los valores de la línea.",
        "Guarde el trabajo. El formulario recupera sus valores iniciales para el próximo registro.",
        "Pulse INICIAR cuando empiece el trabajo. El primer inicio registra fecha y responsable y deja la orden EN PROCESO.",
        "Pulse PAUSAR e indique el motivo. Pulse REANUDAR para abrir un nuevo intervalo. Consulte los motivos en el detalle de pausas de la línea.",
        "Pulse FINALIZAR. Kassa muestra el tiempo real acumulado de los intervalos trabajados.",
    ])
    add_figure(doc, "12b_cronometro_pausa.png", "Registro del motivo de una pausa.")
    add_note(doc, "Trabajo con horas manuales", "Las líneas anteriores con tiempo manual pueden finalizar con sus horas registradas. Si necesita medir trabajo adicional, agréguelo en una línea nueva.")
    add_figure(doc, "13_repuestos_insumos.png", "Figura 29. Sección de repuestos e insumos dentro de trabajos.")
    add_procedure(doc, "Etapa 4: cargar repuestos e insumos", [
        "Permanezca en TRABAJOS Y REPUESTOS y ubique la sección de artículos.",
        "Busque cada artículo y confirme su existencia disponible.",
        "Indique cantidad, tipo de línea y tipo de servicio. Revise el pagador de la regla o elíjalo si ese tipo carece de regla.",
        "Confirme el consumo. El sistema descuenta inventario y lo vincula a la orden sin generar todavía la factura.",
    ])
    add_figure(doc, "14_cierre_entrega.png", "Figura 30. Pestaña de cierre, entrega y factura.")
    add_procedure(doc, "Etapa 5: cerrar y entregar", [
        "En el mismo expediente, abra CIERRE Y FACTURA.",
        "Compruebe que el diagnóstico esté completo y todos los trabajos estén REALIZADOS.",
        "Complete el checklist y registre fecha, usuario que recibe y notas de entrega.",
        "Finalice la orden, seleccione el medio de pago y genere la factura una sola vez.",
        "Compruebe que la orden quede CERRADA y revise la trazabilidad.",
    ], "Una orden anulada debe conservar fecha, motivo y usuario responsable. No elimine el historial operativo.")
    add_figure(doc, "12a_reglas_pagador.png", "Reglas de pagador para mano de obra y repuestos.")
    add_procedure(doc, "Configurar reglas de pagador", [
        "Con un usuario administrador, abra TALLER > EXPEDIENTES y despliegue REGLAS DE PAGADOR.",
        "Seleccione el tipo de servicio. Asigne el pagador de la mano de obra y el de los repuestos e insumos.",
        "Active SUMA A LA FACTURA DEL CLIENTE cuando el pagador sea CLIENTE y corresponda cobrárselo. Pulse GUARDAR REGLA.",
    ], "Kassa aplica la regla a los nuevos registros del tipo elegido. Las líneas a cargo de fábrica o internas quedan fuera de la factura del cliente.")

    add_section_break(doc, "9. Órdenes de alistamiento", "El alistamiento documenta la preparación del vehículo, sus hallazgos y los consumos realizados antes de la entrega o apertura de garantía.")
    add_figure(doc, "08_alistamientos.png", "Figura 31. Orden de alistamiento.")
    add_procedure(doc, "Registrar un alistamiento", [
        "Abra TALLER > ALISTAMIENTOS y seleccione NUEVA ORDEN.",
        "Registre referencia, sucursal, cliente y ejecutor.",
        "Busque o complete VIN, motor, placa, marca, modelo, año y kilometraje.",
        "Indique si el hallazgo ABRE GARANTÍA.",
        "Registre hallazgos, observaciones y revisiones realizadas.",
        "Agregue repuestos e insumos consumidos con sus cantidades y unidades.",
        "Guarde y confirme que el alistamiento aparezca en el historial del vehículo.",
    ])

    add_section_break(doc, "10. Garantías", "La garantía acompaña el caso desde la detección de la falla hasta la aprobación, facturación y pago del fabricante.")
    add_figure(doc, "15_garantias.png", "Figura 32. Consulta y seguimiento de garantías.")
    add_procedure(doc, "Consultar una garantía", [
        "Abra TALLER > GARANTÍAS.",
        "Filtre por vehículo, estado, orden de taller o referencia.",
        "Abra el caso para revisar diagnóstico, piezas, autorización, radicación, decisión, factura y pago.",
        "Actualice el estado cada vez que reciba respuesta del fabricante.",
    ])
    add_figure(doc, "15b_nueva_garantia.png", "Figura 33. Registro completo de garantía.", 6.35)
    add_procedure(doc, "Registrar y tramitar una garantía", [
        "Seleccione NUEVA GARANTÍA y busque el vehículo.",
        "Elija tipo CORRECTIVA o CERO KM y detección en RECEPCIÓN o ALISTAMIENTO.",
        "Asocie la ORDEN DE TALLER, fecha de falla y kilometraje.",
        "Registre causa atribuida, modo de falla, descripción y pieza causante.",
        "Agregue las piezas reemplazadas.",
        "Registre autorización del fabricante y datos de radicación.",
        "Actualice el estado a APROBADA o RECHAZADA; para rechazo, diligencie el motivo.",
        "Complete valores reconocidos, horas y mano de obra aprobada.",
        "Registre factura al fabricante y, cuando ingrese el dinero, fecha y referencia de pago.",
        "Guarde cada etapa para mantener la trazabilidad completa.",
    ])

    add_section_break(doc, "11. Reportes", "Los reportes permiten revisar la operación por fechas, sucursales, productos y cotizaciones.")
    add_figure(doc, "32_reportes.png", "Figura 34. Taller operativo en el centro de reportes.", width=5.45)
    add_procedure(doc, "Generar un reporte", [
        "Abra REPORTES y seleccione el reporte de la operación que quiere revisar.",
        "Seleccione fechas y filtros, pulse GENERAR y consulte los totales. Exporte o imprima cuando la opción esté disponible.",
    ])
    add_procedure(doc, "Consultar el taller operativo", [
        "Abra REPORTES y seleccione TALLER OPERATIVO.",
        "Seleccione el período y la fecha de corte. Ajuste los filtros de punto, marca, modelo, técnico o tipo de orden que necesite.",
        "Pulse GENERAR. Revise entradas, órdenes abiertas y vencidas, antigüedad, puntualidad y estadía.",
        "Pulse DESCARGAR EXCEL para guardar los resultados en las hojas Resumen y Órdenes.",
    ], "Las fechas se muestran en hora de Colombia. El informe señala inconsistencias de fechas y deja pendientes los tickets netos.")

    add_procedure(doc, "Consultar los indicadores de técnicos", [
        "Abra REPORTES y seleccione INDICADORES DE TÉCNICOS. Elija un período de hasta 93 días en hora de Colombia. Puede filtrar por punto, técnico, marca, modelo y tipo de orden.",
        "Pulse GENERAR INFORME. Utilización divide horas trabajadas entre disponibles. Eficiencia divide horas facturadas entre trabajadas. Productividad divide horas facturadas entre disponibles.",
        "Revise los avisos de cobertura. Las horas trabajadas salen de tramos cerrados del cronómetro y excluyen las pausas. Las horas facturadas representan el tiempo estándar registrado en trabajos terminados de cliente o fábrica.",
    ], "Los filtros de marca, modelo y tipo de orden se aplican al trabajo. Las horas disponibles corresponden a toda la jornada del punto. Las horas manuales se muestran aparte.")
    add_figure(doc, "32a_indicadores_tecnicos.png", "Indicadores y horas por técnico y punto.", width=5.45)
    doc.add_page_break()
    add_procedure(doc, "Revisar y exportar las órdenes del informe", [
        "Ubique el detalle por orden y revise el número de OT, el técnico, las horas y los avisos de cada fila. Recorra las páginas para consultar todas las órdenes del resultado.",
        "Pulse DESCARGAR EXCEL en el informe generado. El archivo contiene las hojas Resumen, Técnicos y Órdenes con los filtros aplicados a la última consulta. La hoja Órdenes incluye todas las filas del resultado.",
        "Vuelva a generar el informe después de cambiar un filtro. Un indicador SIN BASE señala que faltan datos para calcular la tasa.",
    ], "Kassa calcula los totales antes de redondear las horas de cada fila.")
    add_figure(doc, "32b_detalle_indicadores_tecnicos.png", "Detalle de las horas por orden y técnico.", width=6.55)

    doc.add_page_break()
    add_procedure(doc, "Calcular la capacidad del taller", [
        "Abra REPORTES y seleccione CAPACIDAD DEL TALLER. Elija el punto y un período de hasta 93 días en hora de Colombia.",
        "Agregue cada tipo de servicio esperado, su cantidad y sus horas estándar por servicio. La demanda suma cantidad por horas estándar de cada fila.",
        "Revise la utilización objetivo y las bahías por técnico. Puede ajustarlas para evaluar el escenario. Pulse CALCULAR CAPACIDAD.",
        "Revise los técnicos y las bahías necesarios. Kassa usa los turnos menos las ausencias, promedia las horas de los técnicos programados y aplica la utilización objetivo. Redondea cada necesidad hacia arriba al entero.",
    ], "El cálculo requiere horas disponibles. Se incluye a cada técnico programado en el promedio, con cero horas disponibles cuando la ausencia cubre toda su jornada.")
    add_figure(doc, "32c_capacidad_taller.png", "Escenario de demanda y capacidad calculada para un punto.", width=5.45)
    doc.add_page_break()
    add_procedure(doc, "Revisar el detalle de capacidad", [
        "En DETALLE DE LA SIMULACIÓN, compare la demanda aplicada con las horas programadas y disponibles de cada técnico.",
        "Para revisar la concentración, consulte las órdenes ingresadas en el período y el técnico principal con más órdenes.",
        "Pulse DESCARGAR EXCEL para guardar el escenario calculado con las hojas Resumen, Demanda, Técnicos y Órdenes.",
    ], "En el ejemplo, la demanda es de 99 h y cada técnico dispone de 40 h promedio. Con una meta del 85 % y un factor de 1,5 bahías por técnico, Kassa estima 3 técnicos y 5 bahías.")
    add_figure(doc, "32d_capacidad_detalle.png", "Disponibilidad por técnico y órdenes usadas para calcular la concentración.", width=6.35)

    doc.add_page_break()
    add_procedure(doc, "Consultar la utilidad bruta de posventa", [
        "Abra REPORTES y seleccione UTILIDAD BRUTA. Elija un período de hasta 93 días y el punto o consolidado autorizado.",
        "Aplique, si lo necesita, los filtros de marca, modelo, tipo de orden y técnico de cabecera. Modelo, tipo y técnico se basan en la OT vinculada. Marca toma la del artículo en mercancía y la del vehículo en mano de obra de taller.",
        "Pulse GENERAR INFORME. Revise la utilidad de mercancía y la mano de obra del cliente y de fábrica en el resumen. Compare los puntos y consulte sus incidencias.",
    ], "Las cifras se expresan en COP sin los impuestos registrados en cada línea. La utilidad de posventa excluye la venta de motos.")
    add_figure(doc, "32e_utilidad_bruta.png", "Filtros y resultados por punto con datos ficticios.", width=6.35)
    doc.add_page_break()
    add_procedure(doc, "Revisar y exportar el detalle de utilidad", [
        "En CORRIENTES DE MERCANCÍA, consulte la venta neta, el costo, la utilidad y el margen de repuestos, lubricantes, accesorios e insumos.",
        "Revise DETALLE POR DOCUMENTO si encuentra cifras PENDIENTES DE DATOS. Use el número de factura, ajuste u OT para localizar el dato que falta.",
        "Pulse DESCARGAR EXCEL para guardar el detalle completo de la última consulta en las hojas Resumen, Puntos, Corrientes y Documentos.",
    ], "Las devoluciones y notas crédito aplicadas restan venta en la fecha del ajuste. La devolución con reintegro de inventario revierte el costo. La revisión de fábrica se valora con la tarifa vigente al realizarse y se suma en la fecha de reconocimiento.")
    add_figure(doc, "32f_detalle_utilidad_bruta.png", "Desglose de corrientes y detalle por documento con datos ficticios.", width=6.35)

    doc.add_page_break()
    add_procedure(doc, "Calcular la absorción de posventa", [
        "Con un usuario administrador y permiso de reportes, abra REPORTES y seleccione ABSORCIÓN DE POSVENTA. Elija el mes y un punto o todos los puntos.",
        "Pulse DESCARGAR PLANTILLA CSV. Agregue las filas GASTO del ERP con el centro de costo, el área, la cuenta, el documento, la línea y el importe neto en COP.",
        "En las filas CIERRE, indique SI o NO para ventas, servicio y gastos. Cuando los gastos estén completos, indique el total de control de las filas aplicadas antes de excluir cuentas. Complete también el cierre de gastos sin centro, con cero si corresponde.",
        "Adjunte el CSV y genere el informe. Compare la fase 1 sobre posventa, la fase 2 sobre posventa y ventas, y la fase 3 sobre las cuatro áreas. Use DESCARGAR EXCEL para revisar gastos y cobertura.",
    ], "El consolidado incluye una sola vez el gasto sin centro. Si falta cobertura, la utilidad bruta es incompleta o el total de control no concilia, las tasas quedan pendientes. Guarde el CSV para repetir la consulta.")
    add_figure(doc, "32g_absorcion_posventa.png", "Absorción consolidada y por punto con un cierre ERP ficticio.", width=6.15)

    add_section_break(doc, "12. Controles diarios y solución de problemas", "Estas listas ayudan a mantener la calidad de los datos y resolver los incidentes más comunes sin alterar la trazabilidad.")
    add_title(doc, "Inicio de jornada", 2)
    for item in (
        "Confirmar empresa, sucursal y usuario.",
        "Abrir caja con el efectivo contado.",
        "Revisar citas, órdenes activas y entregas prometidas.",
        "Revisar alertas de inventario bajo y mercancía pendiente de ubicar.",
    ):
        add_bullet(doc, item)
    add_title(doc, "Fin de jornada", 2)
    for item in (
        "Cerrar o actualizar citas y órdenes atendidas.",
        "Confirmar que entradas, ajustes y traslados tengan soporte y motivo.",
        "Conciliar medios de pago y cerrar caja.",
        "Cerrar sesión en equipos compartidos.",
    ):
        add_bullet(doc, item)
    add_quick_table(
        doc,
        ["Situación", "Qué revisar"],
        [
            ["No aparece una opción", "Permisos del rol, empresa y sucursal asignadas."],
            ["No aparece un producto", "Estado activo, categoría, sucursal, ubicación y existencia."],
            ["No permite trasladar", "Stock del origen, unidad, cantidad y destinos diferentes."],
            ["No permite recibir mercancía", "Proveedor, documento, sucursal, fecha y ubicación de recepción."],
            ["Ingreso de vehículo rechazado", "Cliente, VIN de 17 caracteres, marca/modelo del catálogo, sucursal, combustible y firma."],
            ["VIN rechazado", "Debe tener exactamente 17 caracteres y no estar duplicado."],
            ["Totales de venta diferentes", "Cantidades, impuestos, descuentos, devolución o nota crédito."],
            ["Orden no avanza", "Etapa previa, estado, autorizaciones, trabajos y repuestos pendientes."],
        ],
        [2.1, 4.4],
    )
    add_note(doc, "Soporte", "Al reportar un incidente indique usuario, empresa, sucursal, fecha y hora, módulo, número de documento y pasos realizados. Adjunte una captura sin contraseñas ni información sensible innecesaria.")

    doc.add_page_break()
    add_title(doc, "Resumen de flujos", 1)
    add_quick_table(
        doc,
        ["Proceso", "Secuencia recomendada"],
        [
            ["Venta", "Abrir caja > Seleccionar cliente > Agregar artículos > Cobrar > Entregar comprobante > Cerrar caja."],
            ["Compra", "Crear proveedor > Registrar entrada > Seleccionar sucursal y ubicación > Verificar inventario."],
            ["Ubicación", "Crear ubicación > Entrada directa o traslado > Verificar movimiento y saldo."],
            ["Taller", "Vehículo UIO > Expediente de taller > Ingreso > Diagnóstico > Trabajos > Repuestos > Cierre y factura."],
            ["Garantía", "Detectar > Diagnosticar > Autorizar > Radicar > Aprobar/Rechazar > Facturar > Registrar pago."],
        ],
        [1.35, 5.15],
    )
    doc.add_paragraph("Fin del manual.").alignment = WD_ALIGN_PARAGRAPH.CENTER

    doc.core_properties.title = "Manual del usuario final de Kassa"
    doc.core_properties.subject = "Operación comercial, inventario y posventa"
    doc.core_properties.author = "Kassa"
    doc.core_properties.keywords = "Kassa, TPV, inventario, taller, posventa, manual"
    doc.core_properties.comments = "Capturas con datos ficticios o anonimizados."
    DOCX_PATH.parent.mkdir(parents=True, exist_ok=True)
    doc.save(DOCX_PATH)


def build_markdown() -> None:
    md = f"""# MANUAL DEL USUARIO FINAL DE KASSA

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
"""
    MD_PATH.write_text(md, encoding="utf-8")


if __name__ == "__main__":
    MANUAL_DIR.mkdir(parents=True, exist_ok=True)
    build_docx()
    build_markdown()
    print(DOCX_PATH)
    print(MD_PATH)
