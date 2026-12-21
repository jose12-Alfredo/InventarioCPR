# Historial de asignaciones por activo — 21/12/2026

Estado: **commit local autorizado** tras la revisión de duración e integración. Sin push, sin migraciones del historial ni cambios en las reglas de custodia. Mantenimiento guardado en `f4839a3`.

## Pedido

Ver quién tiene un activo y quién lo tuvo antes sin abrir secciones adicionales, según las láminas 01 a 05 del usuario. La lámina 06 (consulta por persona) era solo de revisión.

## Qué cambió

- **Listado.** Botón «Historial de asignaciones» en Acciones y en cada tarjeta. Si la lista no tiene ancho suficiente para las columnas elegidas, el botón pasa debajo del nombre; nunca aparece dos veces en una fila. El ojo y el menú ⋮ no cambian.
- **Expediente, Asignaciones.** Cabecera compacta (nombre, código, serie, disponibilidad); la foto grande queda en General. Responsable actual destacado una sola vez, anteriores del más reciente al más antiguo y «Ver detalle» en el mismo lugar. «Historial» se llama ahora «Historial técnico». Cuando las pestañas no entran, hay un selector de sección.
- **Movimientos y auditoría.** Frases sencillas con la fecha efectiva separada de la fecha de registro, y el registro original disponible.
- **Estados.** Carga, sin permiso, sin registros («Sin asignaciones registradas. No hay datos para determinar quién lo tuvo antes.») y error con «Reintentar» son distintos.
- **Al cerrar** se conservan búsqueda, filtros, orden, página y posición, y el foco vuelve al botón de origen.
- **Página Asignaciones.** Usa el mismo historial. Las fechas efectivas se escriben y se leen en hora de Bolivia (antes, UTC); el servicio sigue guardando UTC.

## Archivos

- Nuevos: `Application/Assignments/CustodyHistory.cs` (consultas de solo lectura), `Application/Assignments/CustodyText.cs` (fechas y frases), `Components/Assignments/AssetCustodyHistory.razor(.css)`, `InventarioCPR.Tests/CustodyHistoryTests.cs`.
- Modificados: `AssignmentService.cs` (solo un mensaje), `AssetAssignmentPanel.razor(.css)`, `Pages/Assignments.razor`, `TechnicalFormPreview.razor(.css/.js)`, `InventoryAssetCard.razor(.css)`, `LucideIcons.cs` (un icono).
- Eliminado: `AssignmentHistory.razor(.css)`, sustituido por el componente nuevo; no tenía otros usos.

## Verificación (servidor local, PostgreSQL local, datos ficticios)

La compilación, la suite y el navegador se ejecutaron sobre una copia aislada: el commit `25b6c7d` más los archivos de esta fase. **No incluye los cambios de Mantenimiento sin confirmar que otra sesión edita en la misma carpeta**; hay que repetir la suite cuando ambos trabajos se junten.

- **Suite Release:** 269 correctas, 10 omitidas (requieren servicios remotos), 279 en total. Una prueba falló en la copia por no ser un repositorio git; pasó al inicializarlo, sin cambiar código. 12 casos son nuevos.
- **Medición por elemento** a 360, 390, 768, 1024, 1366 y 1440 px en Chrome y WebKit 26: 12 combinaciones sin defectos con la versión final. Con nombres y empresas largos, 8 combinaciones más sin defectos (Chrome 360, 768, 1024, 1440; WebKit 360, 390, 768, 1366). Incluye contención, solapamientos, tamaño táctil, pie que no tapa y Axe.
- **Recorridos:** cierre con botón, Escape y × conservando búsqueda, filtro, página 2, posición y foco; asignación real desde el expediente; teclado; carga, error con reintento y falta de permiso. Chrome 390, 768 y 1440; WebKit 390.
- **10:12 / 10:17:** una transferencia efectiva a las 10:12 y registrada a las 10:17 cierra el período anterior a las 10:12 y muestra las 10:17 solo como registro.
- **Casos:** dos cambios el mismo día, dos períodos separados de la misma persona, devolución, sin registros, 37 períodos y custodia conciliada.
- Detector Impeccable: 0 hallazgos; notas previas de color y tamaño en otras líneas.
- Capturas: `.impeccable/review/custodia-*` y `custodia-largo-*`.

## Fase 1 — revisión conjunta local, 21/12/2026

Se completó la repetición pendiente con los cambios locales de Mantenimiento incluidos. Suite Release: 276 aprobadas, 0 fallidas, 10 remotas omitidas. Anfitrión de prueba con el proyecto actual, Identity, PostgreSQL temporal y datos ficticios. Capturas de Chrome en `.impeccable/review/fase1-*.png`.

- Chrome y WebKit 26 en 360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080: 572 comprobaciones correctas. Un botón por equipo visible, navegación, contención, pie, solapamientos, Axe en detalle, transferencia 10:12/10:17, devuelto, vacío, nombres extremos, conciliado y 36 períodos cerrados más uno activo.
- 35 comprobaciones adicionales en Chrome 768 y WebKit 390: cierre de tres maneras con búsqueda, filtro, página 2, posición y foco; apertura desde General y asignación guardada en ambos. En Chrome además fecha escrita, teclado, carga, error, reintento y permiso. Transferencias y devoluciones verificadas con registros preparados en navegador y por pruebas de servicio, sin repetir su creación desde el formulario.
- WebKit emitió avisos de consola sobre `/_session` en cuatro tamaños sin fallo de recorrido. La duración compacta muestra hasta dos unidades: 2 días, 1 h y 9 min se resumen como «2 días y 1 h». Las dos fechas mantienen los minutos.

## Fase 2 — duración e integración local, 21/12/2026

- Cada período cerrado conserva el resumen de dos unidades. «Ver detalle» incluye todas las unidades no nulas hasta el minuto, a partir de las fechas efectivas visibles. Ejemplo comprobado: 17/12 09:03 a 19/12 10:12 → «2 días y 1 h» y «2 días, 1 h y 9 min». El registro de las 10:17 no extiende el período. En conciliaciones se indica duración mínima desde la confirmación.
- Release, PostgreSQL temporal: 102 pruebas dirigidas aprobadas, sin fallos ni omisiones (custodias, asignaciones, mantenimiento, operaciones, columnas y migraciones de categorías). No es una repetición de la suite completa.
- Chrome y WebKit 26, mismos seis tamaños: 572 comprobaciones de matriz y 35 de recorrido correctas. Se comprobó además el texto de duración y la carga de estadísticas de Mantenimiento en el expediente. Capturas `.impeccable/review/fase2-{cr,wk}-<ancho>-duracion.png`. Aviso de consola `/_session` en WebKit en cinco tamaños sin interrumpir los recorridos. Sin dispositivo físico.
- `MaintenanceModule` y `MaintenanceUploadJournal`: SQL comparado con las migraciones y ejecutado dos veces en local, sin diferencias de modelo ni migraciones pendientes. Restauración en otra base: 8 evidencias y 2 fotos recuperadas, comprobación de archivos faltantes o dañados y de limpieza tras interrupciones. Almacenamiento simulado; falta Cloudinary real antes del uso con evidencias reales.

### Preparación para Git (sin staging)

1. Sobre `25b6c7d`, agrupar las mejoras de Mantenimiento con Operations, registro de subidas, migración y snapshot, permisos, pruebas de operaciones, mantenimiento, integridad de categorías y subcategorías, vistas y documentación asociada.
2. Historial: archivos de la sección «Archivos», incluidas las dos bajas, pruebas y este informe. Separar por sección las notas compartidas en `AGENTS.md` y `.opencode/MEMORY.md`.
3. Revisar aparte el cambio previo de `InventoryColumnPreferenceTests.cs` (validación de tipos). Excluir `design_referencias/`, capturas y anfitriones temporales.

## Límites

- WebKit 26 de Playwright en Windows no implementa los campos de fecha y hora: **escribir una fecha efectiva se comprobó solo en Chrome**. No se probó un iPhone, iPad ni Safari físicos.
- El modelo guarda siempre fecha y hora y no indica si la hora se conocía de verdad.
- Una devolución guarda quién la registró, no quién recibió físicamente el equipo.
- Cada período conserva los datos con los que se asignó; una corrección posterior aparece en Movimientos.
- Si un registro antiguo no tiene operación asociada, se dice que no hay datos; no se completa con datos actuales.
- En períodos conciliados no se conoce el inicio real: se muestra «Confirmado en el sistema» y una duración mínima.

## Lámina 06 — consulta por persona (solo revisión)

- «Empresas, personas y áreas» ya abre a cada persona por su identificador único y muestra cuántos equipos tiene, pero no la lista.
- **Actuales:** el inventario ya admite filtrar por persona (`InventoryScope.WorkerId`).
- **Anteriores:** cada custodia guarda el identificador de la persona, así que los datos existen; falta una consulta de solo lectura.
- Reutilizable: textos de fechas y duración, estilos de los períodos y detalle. No requiere cambios de base de datos ni un módulo nuevo. No implementado.
