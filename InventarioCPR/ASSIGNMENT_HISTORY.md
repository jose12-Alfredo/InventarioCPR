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

## Fase 3 — consulta por persona (local, 21/12/2026)

Asignaciones → **Personas**. Primera versión de OpenCode, completada por otra sesión dentro de Trabajadores; después el usuario pidió auditarla y aprobó pasarla a una pestaña propia. **Aprobada visualmente por el usuario el 21/12; commit local autorizado el mismo día, sin push.** Sin migraciones ni cambios en las reglas de custodia.

### Qué muestra
- **Lista:** nombre, área, código y cantidad de activos de cada persona. Filtros con cantidades: Todas, Con activos, Inactivas con activos. Busca por nombre, área o código, sin tildes, en cualquier orden, al escribir o con Enter. De 50 en 50.
- **Persona:** datos actuales, «Activos actuales» con el tiempo que lleva cada uno y «Asignaciones anteriores» con entrega, devolución o transferencia (y a quién). Diez al inicio y luego de a veinte. Cada período por separado, aunque se repita el activo.
- **Avisos:** «Persona inactiva con 1 activo asignado», con lo que hay que hacer; a Consulta, que no puede registrarlo, le dice a quién avisar. El identificador interno solo aparece en homónimos sin otro dato que los distinga. Una transferencia a alguien con el mismo nombre dice «otra persona llamada…»; un cambio de tipo con la misma persona no se presenta como entrega a otra.
- **«Ver detalle»** usa `CustodyDetail`, el mismo componente del historial por activo: empresas, departamento y nombre guardados al asignar, tipo, cierre, duración completa, quién lo registró y cuándo, y observaciones. Lo que falta se dice; no se completa.
- **«Ver expediente»** abre el activo en la misma pestaña; «Volver a la persona», ×, Escape y «Atrás» regresan con la búsqueda, lo cargado, los detalles abiertos, la posición y el foco.
- **Errores:** si falla «Ver más» o la búsqueda, lo ya mostrado permanece y se reintenta solo esa parte.
- **Administrar:** «Nueva persona» y «Editar datos» (Administrador y Sistemas). Consulta ve todo y no edita. Empresas, áreas y demás catálogos siguen en «Empresas y áreas».

### Cómo está hecho
- `PeopleService.cs` (`PeopleAsync`, `DirectorySearch`), `PeopleDirectory.razor` (lista) y `WorkerCustodyHistory.razor` (persona). `WorkerHistoryAsync` y `CustodyHistoryAsync` comparten `RecordsAsync`. Permiso comprobado en el servidor; solo activos definitivos.
- Direcciones: `asignaciones?vista=personas`, `?persona=ID`, `?vista=empresas` e `inventario?expediente=ID&desde=ID`. `expediente`/`desde` y `persona` son distintos a propósito: durante el cambio de página ambas leen la misma dirección. Una dirección cortada (`?persona=abc`, `?equipo=abc`) no produce error.
- El estado guardado se borra al mostrarse, no al leerse: la página puede iniciarse dos veces al entrar.
- También se corrigió: nombre accesible del menú de usuario e icono de la página de acceso (era el 404 sin identificar).

### Verificación (servidor y PostgreSQL locales, datos ficticios)
- Suite completa: **291 aprobadas, 0 fallidas, 10 omitidas** (remotas). Diez casos nuevos: búsqueda, cantidades y filtros, homónimos, inactivas con activos, permiso, cambio de tipo con la misma persona y nombres de atributos. Después de la suite solo cambió la altura de la columna de personas (CSS y una función JS), comprobada en navegador. Compilación Release sin advertencias.
- Doce combinaciones (Chrome y WebKit 26, seis tamaños), doce pantallas por combinación: contención, solapamientos, tamaño de controles y **todas** las reglas de Axe, sin hallazgos. Recorrido completo en cada una: búsqueda, persona, detalle, expediente y regreso, «Atrás», recarga, «Ver más» y direcciones cortadas. 360, WebKit 1024 y Chrome 768 se recorrieron antes del ajuste de altura, que solo actúa en computadora.
- 41 comprobaciones de estado (23 en Chrome, 18 en WebKit): Consulta, Sistemas y Administrador; crear y editar persona, homónimo existente, aviso de cambios sin guardar al cambiar de pestaña; en Chrome, además, fallos simulados y reintento. Regreso desde el expediente repetido 24 veces sin fallos.
- Encontrado y corregido al probar: contraste de la fila elegida, regreso que a veces no reabría el detalle, «Ver esta persona» que no abría a la persona y buscador fuera de la vista al consultar a alguien del final.
- Prueba independiente de otra sesión en su propia copia, con ambos motores, seis tamaños y regresión del historial por activo: sin fallos bloqueantes. De ahí salió el aviso para Consulta, comprobado después en ocho combinaciones de rol, tamaño y motor.
- Detector de Impeccable: sin hallazgos. Consola: solo el aviso `_session` de WebKit, una consulta cancelada al salir.
- Capturas en `.impeccable/review/personas-20261221/` (`resumen-*` para revisar). Las `persona-*` y `persona2-*` son de versiones anteriores.

### Límites
- En WebKit, el Tabulador no llegó a las personas de la lista en la prueba independiente; en Chrome sí. Safari suele saltar los enlaces con Tab según sus ajustes: no se confirmó que esa sea la causa.
- Sin celular ni Safari físicos: es emulación. Cloudinary real sin probar.
- El área y el nombre de la persona se conservan en cada período; los cambios de sus datos se consultan en «Cambios en los datos de la persona».
- Al guardar una edición del expediente abierto desde una persona, se queda en Inventario; «Atrás» vuelve a la persona.

## Aviso de cambios sin guardar (local, 21/12/2026)

Pedido por el usuario («Sí, corrígelo») después de los commits `6d2a06e` y `814c4e7`. Commit local autorizado el 21/12 («Sí, autorizo»); **push sin autorizar.**

- **Causa:** los enlaces y «Atrás» cambian la página en el navegador (navegación mejorada de Blazor) sin consultar al componente, así que `NavigationLock` no se entera. Se reprodujo antes de corregir en Asignaciones, con el menú y con «Atrás».
- **Corrección:** componente `Shared/UnsavedChanges.razor`, que deja una marca en la página mientras hay algo escrito, y `wwwroot/js/unsaved-changes.js`, cargado antes que Blazor, que pregunta al pulsar un enlace o «Atrás». Cancelar conserva lo escrito, la dirección y la posición; en celular cierra el menú. Se pregunta una sola vez, también hacia páginas de cuenta.
- **Dónde:** Asignaciones (asignar, transferir, devolver, catálogos), edición de datos de asignación en el expediente, ventana de crear o editar persona, empresa y área, Categorías y registro de Mantenimiento.
- **También:** al aceptar salir de un activo abierto por su dirección se muestra el listado, y la ventana de edición se cierra si la página cambia debajo.
- **Verificación:** 150 comprobaciones en Chrome y WebKit 26, a 1440 y 390, en cuatro formularios: sin cambios no pregunta, cancelar y aceptar con menú y con «Atrás», seguir escribiendo después, recarga, otra pestaña y página de cuenta. Diez más sobre la ventana de persona, un activo abierto por dirección y salir después de guardar. Suite completa: 293 aprobadas, 0 fallidas, 10 omitidas (remotas), con dos pruebas nuevas.
- **Después, a pedido del usuario («Sí, corrige también esos dos defectos»):**
  - **Registrar equipo** (Inventario) usa el mismo aviso: con la ventana abierta y algo escrito, «Atrás» y recargar preguntan; cancelar deja la ventana y lo escrito. El aviso solo cuenta con la ventana abierta, porque el campo que pierde el foco al cerrarla vuelve a marcar un cambio, y la página se redibuja al cerrar con Escape.
  - **Saltar al contenido** llevaba a Inicio: la dirección base convertía `#main-content` en otra página. Ahora pone el foco en el contenido sin navegar ni preguntar, y lo deja debajo de la barra superior fija.
  - 54 comprobaciones en Chrome y WebKit 26, a 1440 y 390, sin fallas; se repitieron las del aviso anterior y las de Personas. Suite completa otra vez: 293 aprobadas, 0 fallidas, 10 omitidas (remotas). Capturas `skip-*` en `.impeccable/review/`.
- **Límite:** no se probó en un celular físico, incluido el gesto de deslizar para volver.
