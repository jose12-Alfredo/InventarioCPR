---
version: 1
slug: "assignments-and-availability"
primary_target: "Components/Pages/Assignments.razor"
related_targets: ["Components/Assignments/DirectoryEditor.razor", "Components/Assignments/AssignmentHistory.razor"]
---

# Empresas, custodias y disponibilidad

Mode: Operate
Scope: extensión aprobada de Inventario y activación del módulo Asignaciones. Conservar shell violeta, formularios existentes y detalle en ventana amplia; no agregar un lateral permanente.

## Direction contract

THESIS: conocer inmediatamente cuántos definitivos están libres/ocupados y quién los tiene, sin convertir ausencia de conciliación o condición técnica en un tercer estado.

OWN-WORLD: conservar paleta CPR, tipografía Aptos/Segoe UI, superficies blancas, bordes finos y violetas de selección del sistema. Exactamente tres indicadores compactos solicitados por el usuario, sin números de demostración en producción.

STORY: activo seleccionado → empresa → responsable → confirmar clasificación y custodia en una transacción. Crear/editar catálogos junto al selector, sin abandonar ni perder el formulario. Área/departamento opcionales, inspección formal opcional y explícita; administrar catálogos conservando historia.

FIRST VIEWPORT: listado visible sin consulta previa, buscador principal con filtros secundarios, indicadores compactos y tarjetas de Inventario en móvil. Seleccionar abre el resumen y formulario existente; regresar actualiza custodia, filtros y foco. Catálogos, historial y confirmación se conservan. Evidencia: `../../ASSIGNMENT_ASSET_LIST.md`.

REFINEMENT07/12: título2rem y regreso secundario, navegación de dos vistas, lupa/buscador amplio y filtros contiguos, tres indicadores uniformes. Tarjetas compactas con pie alineado por fila; información sin recortar. Barra global sin cambios.24combinaciones de datos habituales/extremos y seis tamaños en Chromium/WebKit26,400inspecciones de tarjetas,12pruebas adicionales de controles y2regresiones Inventario;2recorridos de custodia. Detectorlayout[] y revisión visual final. Capturas `assignment-density-*`, aprobadas visualmente por el usuario el 07/12; publicación autorizada.

PERSONAS21/12: tres pestañas, Activos | Personas | Empresas y áreas, según la dirección. Personas: consultar primero, administrar aparte; lista con buscador fijo y persona al lado desde 60rem de contenedor, una u otra a pantalla completa por debajo. Detalle en `DESIGN.md` y `ASSIGNMENT_HISTORY.md`.

AREA07/12: una sola fila/columna «Área» (efectiva). Ocupado = área del responsable con nota «Según el responsable» y sin acción Cambiar; libre = área propia opcional. Sin selector de área al asignar/transferir; la devolución avisa que queda sin área; editor de persona avisa cuántos activos cambiarán. Ver `../../EFFECTIVE_AREA.md`.

FORM: extensión de la composición existente, fijada por el requerimiento del usuario, sin nueva identidad visual ni torneo de conceptos. La auditoría se consulta progresivamente; formularios responsivos con controles nativos y etiquetas específicas.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance

## Verificación

Estado vigente03/12/2026: migraciónContextualAssignments aplicada solo a la rama autorizada de pruebas; suite real122/0/0 y102checks estado/viewport (60+36+6), seis tamaños, sin violaciones Axe detectadas/overflow/errores de página. Impeccable fresco/delta ship; foco recordado antes de deshabilitar y restaurado al cerrar/reutilizar; error worker desaparece al corregir; nombres área/inspector/parent con wrap. Tab/Shift+Tab/Escape/descarte/tacto sintetizado y espacio reducido390x500, expediente amplio/foto privada, vacío/Consulta y muestreo inventario/categorías/biblioteca verificados. Reglas Axe incompletas documentadas; no hardware/teclado físico/Safari ni nuevo Render. CONTEXTUAL_ASSIGNMENTS.md conserva evidencia, manifiesto y límites. Las cifras locales siguientes son históricas, no se suman.

Extensión contextual local:112aprobadas/0fallidas/10remotas omitidas de122;72checksestado/viewport en seis tamaños, Axe0/overflow0/errores0. Crear empresa/persona sin organización, área sin departamento, departamento contextual, inspección opcional explícita, guardado conjunto/rollbackreal y reintento, transferir/devolver y roles comprobados en Chrome visible local. Revisión fresca/delta ship: P2errorfuera de vista y nombres cortados resueltos con foco/errorenpie/textowrap. Comparación83a local14→5clics6→2campos10→0listas2→0vistas;tiemposdelguion no promesa humana. Evidencia CONTEXTUAL_ASSIGNMENTS.md y capturas assign-context-*. Migración20261201210110preparada, noNeon/nopublicación;las verificaciones siguientes son históricas.

Pruebas locales y capturas iniciales en `.impeccable/review/assignments-*`. Validación autorizada posterior con Neon/Cloudinary reales y fixtures nuevos en `.impeccable/review/assignments-neon-*`: 78 checks (13 estados ×6 viewports), Axe0/overflow0/pageErrors0, teclado/tacto sintetizado, visor contain y privacidad aprobados; detector `[]`. Ninguna de esas capturas es una publicación Render. Esquema en `ASSIGNMENTS.md`; evidencia y límites de ambas fases separados en `ASSIGNMENTS_NEON_VALIDATION.md`.

66 comprobaciones de viewport/estado, Axe0/overflow0/errores0, teclado y tacto sintetizado aprobados, incluidas Borradores y las tres formas de movimiento con condiciones explícitas. El revisor independiente pidió corregir selección visual; se ajustaron aria-pressed y CSS y el verdict pass la calificó resuelta, disposition ship. También revisó los campos de inspección y la ausencia de disponibilidad en borradores, sin defectos materiales en ese delta. Documentador confirmó continuidad de tokens CPR; se actualizó solo prosa de Layout/indicadores/rutas, sin nuevos tokens ni rasters para publicar.
