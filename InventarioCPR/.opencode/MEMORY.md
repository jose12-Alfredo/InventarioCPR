# MEMORY — InventarioCPR

- 21/12, verificación posterior en Neon de pruebas y Cloudinary: `MNT-000001` ficticio completado, Bs 75, dos adjuntos confirmados. Conservar los datos. Correcciones locales de búsqueda, condición y distribución mensual, 39 pruebas dirigidas correctas. Identificadores, evidencias y alcance de Identity local en `MAINTENANCE.md` §17. El 22/12 se autorizó el octavo commit local, sin push.

- 21/12, `3a8d087`: tras el ensayo y la autorización expresa, se aplicaron las dos migraciones de Mantenimiento en Neon `test-migracion-inicial`. Cero pendientes; 46→55 tablas, 1705→1713 filas, datos previos y 3 contadores conservados. 50 fotos verificadas antes. Sin respaldo cifrado por decisión del usuario. Rol `inventariocpr_app` ausente; permisos sin validar. Sin publicación. Estado vigente frente a notas anteriores: `MAINTENANCE.md` §§15–16.

- 21/12: commits locales `f4839a3` y `03d9c9b`. Fase 3 (consulta por persona) en commit local, sin push: el usuario aprobó pasarla a la pestaña **Personas** de Asignaciones, con las correcciones de la auditoría. Suite 291/0/10. Evidencia, capturas y límites en `ASSIGNMENT_HISTORY.md`. Aprobada visualmente el 21/12 («Sí, apruebo»). Commits `6d2a06e` y `814c4e7`.
- 21/12: Mantenimiento probado con Cloudinary real y archivos ficticios (base local). Corregidos dos fallos de PDF: nombre con «.pdf» y lectura por descarga privada. Cinco archivos ficticios quedan en `inventariocpr-pruebas/validacion-mantenimiento-20261221`. Commit local autorizado el 21/12; push sin autorizar. Detalle en `MAINTENANCE.md` §14.
- 21/12: corregido en local, sin commit, el aviso de cambios sin guardar con el menú y «Atrás» (`UnsavedChanges`). Después: «Registrar equipo» avisa con «Atrás» y «Saltar al contenido» ya no lleva a Inicio. Commit local autorizado el 21/12 («Sí, autorizo»); push sin autorizar.

- 21/12: autorizados commits locales de Mantenimiento (`f4839a3`) e historial por activo y desarrollo local de la consulta por persona. Sin push ni servicios externos.

## Módulo de Mantenimiento — en desarrollo local, 18/12/2026

- **Estado al 21/12/2026:** commit local `25b6c7d`, sin push. Después, sin commit: respaldo y reposición de evidencias, limpieza persistente (`maintenance_uploads`, migración `20261221144956_MaintenanceUploadJournal`, solo local), celular compacto e indicadores del mes separados de los acumulados. Auditoría conjunta local: corregidos el margen de 24 horas, el límite concurrente de 60 evidencias, el selector móvil y las etiquetas del historial. Evidencia y límites en `MAINTENANCE.md` §§12–13. Pendiente: Cloudinary real antes de evidencias reales; push sin autorizar.
- Pedido del usuario: módulo integral de mantenimiento. Análisis previo: no existía nada implementado (solo RN-040 a RN-054 como reglas propuestas). Decisiones del usuario registradas en `AGENTS.md`. Sin commit/push/Render/Neon. Estado, evidencia y límites en `MAINTENANCE.md`.
- Implementado y verificado en local el 18/12: migración aditiva `20261218162649_MaintenanceModule` (8 tablas `maintenance_*`, probada solo en PostgreSQL local), servicios en `Application/Maintenance`, vistas en `Components/Maintenance`, regla RN-144. Suite Release 241/0/10; matriz Chromium y WebKit 9 anchos × 10 pantallas 180/180 sin desbordes, solapamientos ni violaciones Axe; diez recorridos reales como usuario.
- Revisión del 18/12 autorizada por el usuario (puntos 1–3 de la auditoría de fechas y siete observaciones). Ya implementada:
  - programación individual con advertencias y bloqueo solo de duplicados reales;
  - contexto histórico en la fecha real de inicio (`MaintenanceContextResolver`), con «Sin información histórica» distinto de libre y completado manual justificado;
  - registro y última modificación; fechas DD/MM/AAAA fijas con lectura escrita junto al selector; correctivos sin lista.
  Columnas nuevas dentro de la misma migración no publicada. Suite 248/0/10 normal y en modo servidor UTC (`INVENTARIOCPR_TEST_SERVER_TZ=UTC`); navegador en anfitrión UTC; matriz 99/99 en Chromium y WebKit. Detalle y límites en `MAINTENANCE.md` §10.
- Última revisión pedida por el usuario el 21/12 (seis puntos), hecha en local:
  - preventivos proyectados en la vista anual y mensual, solo lectura: nunca guardarlos ni contarlos en las estadísticas;
  - aviso de trabajo repetido con confirmación auditada;
  - migración y reversión probadas sobre copias locales: revertir = código anterior y conservar las tablas, nunca `Down` sin respaldo;
  - fallas de almacenamiento sin archivos sueltos ni pérdida de lo escrito;
  - aviso `_session` de WebKit: consulta cancelada al salir de la página, no es un fallo.
  Suite 257/0/10 en modo normal y UTC. Evidencia en `MAINTENANCE.md` §11. Respaldo de evidencias incorporado posteriormente (§12).
- **Autorización del 21/12:** el usuario revisó las capturas y la documentación y autorizó **solo un commit local** del avance. **Push a `main` no autorizado todavía**; tampoco Render ni Neon. Antes de integrar pidió: respaldo y restauración de evidencias (crítico), limpieza persistente de archivos huérfanos, planificación mensual y anual más compacta en celular, e indicadores del mes separados de los acumulados.
- WebKit de Playwright en Windows no implementa `input type="date"`: no sirve para probar fechas. No se probó Safari real, iPhone ni Cloudinary real. Commit local autorizado el 21/12; push pendiente de autorización. No aplicar la migración en Neon sin su propia autorización.

## Historial de asignaciones por activo — local, 21/12/2026

- Fase 2 local: detalle con duración hasta el minuto para períodos cerrados, mínima desde la confirmación en conciliaciones. Resumen compacto. 102 pruebas dirigidas correctas, incluidos respaldo/restauración y migraciones; 572 + 35 comprobaciones de navegador correctas. Evidencia y agrupación propuesta para Git en `ASSIGNMENT_HISTORY.md`. Pendiente Cloudinary real con autorización.

- Fase 1: repetición conjunta con Mantenimiento completada en local (276/0/10; 572 comprobaciones de matriz y 35 de recorrido correctas). Capturas `fase1-*` y límites en `ASSIGNMENT_HISTORY.md`. Pendiente de aprobación visual.

- Implementado en local, pendiente de aprobación visual; sin commit, push, Render, Neon ni migraciones. Reglas en `AGENTS.md`; archivos, evidencia y límites en `ASSIGNMENT_HISTORY.md`.
- Suite 269/0/10 sobre `25b6c7d` más esta fase, sin los cambios de Mantenimiento aún sin confirmar: repetirla al juntar ambos trabajos.

## Panel «Columnas» de Inventario — en GitHub, 18/12/2026

- El usuario envió una foto de cómo quiere el panel: lateral derecho, alto completo, página oscurecida, casillas y botón «Aplicar». Tras ver las capturas, el usuario autorizó subirlo («Sí, subilo», 18/12): commit y push a `main`. **Sin Render ni Neon**: la publicación en Render la hace el usuario.
- Las casillas son un borrador: la tabla cambia y la cuenta guarda solo con «Aplicar»; ×, Escape o clic fuera descartan. Sigue siendo un popover nativo; el foco entra al abrir y vuelve a «Columnas» al cerrar (Safari no enfoca botones al hacer clic). Evidencia en `INVENTORY_COLUMNS_PANEL.md`.

## Arranque de Inventario — en GitHub, 18/12/2026

- Corregida la doble carga (vista previa sin datos, una sola lectura en vivo) y la activación de los controles antes de tener datos. Además, los filtros ya no se aprietan en el primer instante en celular. Suite 191/0/10. 12 combinaciones de arranque y 96 comprobaciones del selector, sin defectos.
- El cuelgue de «Equipos de Computación» no se reprodujo, ni con la base lenta: causa sin confirmar. Detalle en `INVENTORY_STARTUP_FIX.md`. Commit y push a `main` autorizados por el usuario el 18/12 («Sí, subilo»); Render lo publica el usuario.

## Rediseño del listado de Inventario — aprobado y subido a `main`, 15/12/2026

- Autorización posterior 15/12: el usuario pidió «aber desplegalo» tras revisar las capturas; commit/push a `main` autorizados, sin Render, Neon ni servicios remotos (Render lo publica el usuario). Las prohibiciones inferiores describen el estado previo.
- Brief del usuario con maqueta: Inventario con sistema C&P. Prohibidos commit, push, Render, Neon y servicios remotos hasta su aprobación visual. Sin Exportar ni Notificaciones; sin cambios de datos ni reglas.
- Código: `TechnicalFormPreview` (listado nuevo `inv-*`, filtros compactos por `ResizeObserver` → `SetCompactFilters`, menú ⋮ fuera de tabla/tarjetas, `EditFromListAsync`), `InventoryAssetCard Detailed`/`Menu` (Asignaciones conserva la variante de botón), `AssetAvailabilityBadge` con colores C&P, `Inventory.razor` sin encabezado propio. «Registrar equipo» sustituye a «Nuevo activo».
- Verificación local con datos ficticios en `inventariocpr_inventory_ui` (PostgreSQL 55443, anfitrión del scratchpad en 7602): Release 0/0, suite 191/0/10, 80/80 estados × Chromium y WebKit (320–1920), Axe 0, detector 0 en código nuevo. Token nuevo `--ds-fs-dense` (13 px) para tablas densas. Resultados y límites: `INVENTORY_REDESIGN.md`.

## Cierre de reutilización autorizado — local,14/12

- Autorización posterior14/12: usuario pidió «subilo» tras recibir resultados/capturas; permite commit/push de esta fase a `main`, excluyendo material ajeno y privado. Sin intervención en Render ni servicios remotos. Las prohibiciones inferiores describen el estado anterior a esa aprobación.

- Usuario pidió corregir WebKit26 y agregar guardado individual/múltiple en biblioteca antes de herencia. Implementados `LibraryExport.cs` y `LibraryExportDialog`; `SaveLibraryCore` compartido con editor, versiones/tablas actuales, sin migraciones. Conservar todo/origen/valores, deduplicación completa e inactivos, conflictos, revisión/recibo/locks/auditoría y atomicidad; RN-143.
- Causa exacta reproducida: `cat-tree-menu` popover nativo, aun cerrado, era descendiente del árbol que pasa a display:none al elegir. Mover panel fuera del árbol corrige, sin eliminar menú/acciones. Reponer ancestry en navegador corregido reproduce bloqueo. Sesión validada/WSconectado y sin excepción servidor; no falloSQL/_session. Diagnóstico y límites en `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`.
-191aprobadas/0fallidas/10remotasomitidas;35regresiones finales. Recorrido guardar→reutilizar→editarcopia→versionar→aplicarexplícito pasaChrome/WK26táctil.24estados únicos(2×6×2), matrizfinal repetida sin sumarlos;sinincidencias internas/Axe. Recuperación real tras otra pestaña, focoerror/éxito yEscape/retorno albotóntocado enWebKit pasan. `rememberEditorFocus` admiteopeneropcional sin cambiarlosllamadoresanteriores.
- Nuevas capturas `library-export-*`, guionesR2/finalmatrix/recovery en Temp/opencode/category-proof-20261214. Se conservan12categorías yfixtures/ampliaciones deesta prueba enbase local existente. Sin Render/Neon/Cloudinary/DPpersistente/credenciales, commit o push. **Pendiente aprobación visual; herencia y mejoras globales siguen fuera de alcance.**

## Histórico — comprobación inicial de tres categorías y nueve subcategorías,14/12

- Creación real mediante navegador local con Identity: PRUEBA·Informática (Laptops/Monitores/Impresoras), Mobiliario (Sillas/Escritorios/Estantes) y Audiovisual (Cámaras/Proyectores/Audio).12registros,0activos; conservados en base local identificada en `CATEGORY_REUSE_VALIDATION_20261214.md`.
-16puntos comprobados: copia Laptops→Sillas/Cámaras, edición independiente, conflictoColor, reimportación bloqueada, biblioteca→Impresoras/Estantes/Audio, versión2 explícita soloEstantes, copiaImpresoras→Proyectores conserva vínculo/v1. No hay herencia automática ni acción subcategoría→biblioteca: son funciones ausentes, no pruebas positivas de esas capacidades.
- Chromium seis tamaños: selección táctil/panel/conflictos/límites internos sin incidencias. WebKit26 escritorio: copia/biblioteca/recarga correctos. **Bloqueo reproducido en WebKit26 móvil390 al seleccionar Cámaras**, renderer deja de responder; causa pendiente. Anularreveal/anclas no resolvió. Error adicional/_session registrado; relación causal no confirmada. No declarar todoWebKitaprobado. Anfitrión actual usaIdentity; anteriorrediseñono.
- Evidencia externa `Temp/opencode/category-proof-20261214`, capturas `category-proof-*` ignoradas. Sin cambios a código de aplicación, servicios remotos, migraciones nuevas, commit o push. Se conservan datos locales al detener servicios.

## Trabajo vigente — preparación para la operación real (en GitHub)

- Commit y push a `main` autorizados por el usuario el 10/12 («Sí, ya lo apagué»), con Auto-Deploy apagado en Render según confirmó. La publicación en Render la hace el usuario a mano.
- 10/12 el usuario autorizó preparar en local todo el código previo a inventariar CPRSA, DMA y MAA. Guía completa y pasos exactos: `PRODUCTION_SETUP.md`.
- **Decidido e implementado:** candado de dos niveles en PostgreSQL, clasificación histórica guardada en cada revisión, ficha de entorno por base, guardia única de pruebas, cambio y restablecimiento de contraseña con Identity, y consola `InventarioCPR.Operations` (preparar, respaldar, restaurar, actualizar).
- Migración `20261210172516_OperationalReadiness`: **aplicada el 10/12 en Neon `test-migracion-inicial`** con autorización («Sí, actualizar pruebas») y marcada `Pruebas`. Antes se copió la base cifrada y se ensayó en local. 44 tablas y 1656 filas idénticas; 225 reglas, funciones y migraciones iguales al ensayo; 28 triggers habilitados. La versión nueva arranca en local contra esa base. La publicada siguió respondiendo `/healthz` y `/acceso`; sus pantallas internas no se recorrieron.
- Estrategia: proyecto Neon nuevo, mismo Render con publicación manual, misma cuenta Cloudinary con carpeta y clave propias (su política prohíbe varias cuentas), certificado nuevo, dos cuentas de base limitadas.
- Ensayo local completo con producción simulada (PostgreSQL con TLS, aplicación publicada, cuenta limitada), respaldo y recuperación idénticos. Cloudinary real, Neon real y iPhone físico: sin probar.
- Identity 10.0.16 desde el 10/12 (CVE-2026-136581), con EF Core 10.0.16 como dependencia. Suite 172/0/10 y aplicación publicada comprobada en local. El SQL revisado de migraciones aplicadas conserva su anotación 10.0.9: no regenerarlo; `ReviewedScript` ignora solo esa versión.
- Límite de acceso de 5 intentos por minuto global, conservado.
- Expandir/contraer en Categorías: terminado. Detalle en `SUBCATEGORIES.md`.
- Selector jerárquico de categorías (Fase B): **terminado y en GitHub**, commit `5b71c4c` en `main` (14/12). El usuario lo aprobó visual y funcionalmente y pidió solo subirlo a GitHub, **sin publicar en Render**; la versión publicada no se comprobó. Un componente `CategoryPicker` en Inventario, Asignaciones y Registro; sin migración ni cambios Neon/Cloudinary/DP/credenciales. Verificación local: Chromium/WebKit 26 × seis tamaños × datos normales/extremos, 168 mediciones con 0 defectos; suite 184/0/10; lo subido compila sin errores por separado. Capturas `picker-*` y `final-selector-*`. Detalle en `SUBCATEGORIES.md`.
- Protección ante desconexiones (Fase A): **pendiente, solo documentada** en `CONNECTION_INTERRUPTIONS.md`; no implementar sin nueva autorización.
- Versión `e01e8aa` publicada en Render; recorrido de lectura correcto el 10/12. No se confirmó si la publicó el usuario a mano o Auto-Deploy.
- Inicio e Inventario («Sí, corregir»), subidos a `main` el 14/12 junto con el rediseño: Inicio describe lo que el sistema ya hace y enlaza los tres módulos; aviso de pruebas según el entorno; «Definitivos/Borradores» y el título de Inventario alineados; cruces decorativas separadas del texto. Chromium y WebKit 26, seis tamaños: 0 defectos, Axe 0, enlaces por teclado; suite 172/0/10. Capturas `home-*`.
- Prueba pedida por el usuario el 10/12 en Render con la base de pruebas: creadas `Muebles › Sillas` (característica Color), `Escritorios` y `Mesas`; `EQ-00015` «PRUEBA - Silla de ejemplo» finalizada con foto sintética; activos 81→82. Filtro «Todo en Muebles» correcto. Conservar como datos ficticios. Hubo un corte de conexión de unos 20 s que se recuperó solo, sin error registrado por la aplicación; causa no confirmada.
- `EQ-00006` de la base de pruebas parece un activo real (foto, CPRSA, Contabilidad): si lo es, registrarlo de nuevo en la base real; nombre «Dell» y marca «Hp» no coinciden.
- PostgreSQL local en `%USERPROFILE%\InventarioCPR-dev`, puerto 55443; se apaga al terminar cada tarea.
- Consulta de solo lectura a la rama de pruebas: PostgreSQL 18.7, 12 MB, 23 categorías, 81 definitivos, 13 borradores, 1 cuenta.

## Sistema de diseño C&P y rediseño de Categorías (14/12/2026), en GitHub

- Brief del usuario con maqueta y logotipo C&P: nuevo sistema (`wwwroot/css/design-system.css`, Inter en `wwwroot/fonts`, Lucide en `Components/Shared/LucideIcons.cs`, logo `wwwroot/img/cp-logo.png`, `PageHeader.razor`, `shell.js`). Armazón grafito (MainLayout/NavMenu) y Categorías reescritos; `form-ux.js` gana `reveal`. DESIGN.md, PRODUCT.md y `.impeccable/design.json` declaran la paleta nueva.
- Verificado en anfitrión local del scratchpad con PostgreSQL 55443 (base desechable `inventariocpr_redesign_ui`): Build Release 0/0, suite 187/0/10, 110/110 estados × Chromium y WebKit en 320–1920, recorrido funcional con guardado (20/20, 19/19, 19/19), menú móvil, Axe 0, detector solo «Inter». Detalle: `DESIGN_SYSTEM_REDESIGN.md`.
- Otra sesión («InventarioCPR desarrollo continuado») pidió conservar `.category-admin__import`, el foco en `importDone` y `fitPanel` de CategoryPicker: conservados.
- Commit y push a `main` autorizados por el usuario el 14/12 («subí el rediseño igual»), sin publicar en Render. Pendiente: migrar los demás módulos en fases propias. Sin Render.

## Reutilizar características — Fase 1 (14/12/2026), aprobada y en GitHub

- 14/12 el usuario aprobó la propuesta en dos fases y autorizó solo la Fase 1 en modo Build. Sin commit/push/Render/Neon/migraciones hasta su aprobación. Fase 2 (herencia) aprobada solo como concepto; espera la revisión de la Fase 1.
- Hecho: `Application/Categories/FormImport.cs` (vista previa e importación en una transacción), `BindAsync` → `BindAsync` + `BindCore`, panel en `Categories.razor`/`.css` con `CategoryPicker` y `StatusBadge`, `FormImportTests.cs` (3 pruebas). Ajuste compartido en `CategoryPicker.razor.js`: el panel se limita al espacio disponible (WebKit 26 lo dejaba salir arriba).
- 14/12 el usuario aprobó la Fase 1 visualmente («Sí, apruebo») con las capturas `final-importar-{computadora,tablet,celular}.png`. Commit y push a `main` autorizados el 14/12 («Sí, prepáralo»), solo con la Fase 1 y separada del rediseño de Categorías de otra sesión; sin publicar en Render. La Fase 2 espera su autorización.
- Evidencia y números en `FORM_IMPORT.md`. Guion local de navegador `import.cjs` en el scratchpad (`area-verify`), con datos ficticios.
- Los cambios de Inicio/Inventario se subieron después, junto con el rediseño.

## Categorías y subcategorías — migrada y publicada

- 10/12 usuario pidió categorías/subcategorías y aprobó el diseño («Sí, implementar»). `EquipmentCategory.ParentId` opcional, dos niveles, ficha/activos/historial intactos en la subcategoría. Migración aditiva `20261210151642_CategoryParents` y `CategoryParents.review.sql`; **aplicada 10/12 en Neon `test-migracion-inicial`** con autorización («Sí, aplicar en Neon»): 9 Inventory, 0 pendientes, huellas de 44 tablas idénticas salvo el historial de migraciones. Reglas, pantallas y límites en `SUBCATEGORIES.md`.
- Suite local 136/0/10 (nueve nuevas, `SubcategoryTests`), Chromium/WebKit 26 × seis tamaños × datos normales/extremos: 144 comprobaciones, Axe 0, sin overflow. Capturas `subcat-*`. Corregidos selectores del registro cortados en WebKit y el límite de nombre 120→100.
- Publicación a `main` autorizada por el usuario el 10/12 («Sí, súbelo»), sin deploy manual ni cambios Render/Cloudinary/DP/credenciales; el push puede activar el Auto-Deploy existente.

## Área efectiva única — validada y publicada

- 07/12 el usuario aprobó una sola Área (ocupado = área del responsable; libre = área propia opcional; devolución deja sin área, opción B). Sin migración. Servicios, consultas, interfaz y siete pruebas actualizados; detalle en `EFFECTIVE_AREA.md`.
- Build Release 0/0, detector Impeccable `[]`, suite completa con PostgreSQL local 127/0/10. Navegador: 12 combinaciones Chromium/WebKit 26 × seis tamaños, 0 defectos por elemento/Axe/overflow; recorridos asignar/devolver/clasificar/editor de persona en ambos motores; la devolución audita `"OwnerAreaId":null`. Corregido `landmark-unique` previo en «Asignación actual». 07/12 el usuario autorizó commit/push a `main` («Si, subi los cambios»); sin deploy manual ni cambios Render/Neon/Cloudinary/DP/credenciales, el push puede activar el Auto-Deploy existente. Fases nuevas requieren su propia autorización.
- PostgreSQL 17.4 local nuevo en `%USERPROFILE%\InventarioCPR-dev` (`pgdata`, 127.0.0.1:55443). El de Temp (`opencode/pgsql`, `dynamic-categories/pgdata`) quedó dañado por la limpieza de Windows y no se usa.
- El recorte con elipsis de la tabla de Inventario se corrigió después (ver sección siguiente).

## Tabla de Inventario sin recortes — publicada

- 07/12 el usuario pidió mostrar todo completo. Solo CSS: código/nombre/Prop.·Uso y etiqueta de condición envuelven (sin elipsis/nowrap/overflow oculto); Categoría/Área/Responsable con interlineado propio. La anulación de tarjetas para la condición perdía por orden de carga: también se cortaba en móvil; corregido en la regla base. Nueve columnas, anchos, tarjetas e identidad conservados.
- Chromium/WebKit 26 × seis tamaños, datos normales y extremos: tabla 242/231→0 defectos por celda, tarjetas 27–29→0, expediente 0, Axe 0, sin scroll de tabla ni página. Build 0/0, detector `[]`. Detalle `INVENTORY_TABLE_CONTAINMENT.md`, capturas `table-*`. Publicación a `main` autorizada por el usuario el 07/12 («Sí, súbelo»), sin deploy manual ni cambios Render/Neon/Cloudinary/DP/credenciales; el push puede activar el Auto-Deploy existente.

## Listado visible de Asignaciones — diseño aprobado y publicado

-07/12 usuario aprobó funcionalidad y pidió compactar distribución. Ajuste ejecutado con Impeccable: título2rem, enlace secundario, navegación discreta, buscador ancho con lupa/filtros al lado, indicadores iguales y tarjetas de tablet con pie alineado. Barra global intacta.24combinaciones habituales/extremas/Chromium/WebKit26/seistamaños,400tarjetas,12controles expandidos,2regresiones Inventario y2recorridos de custodia. Primer activo390WebKit651→386pxaprox. Build0/0. Nuevas capturas `assignment-density-*` y evidencia en `ASSIGNMENT_ASSET_LIST.md`. Sin nuevas migraciones/servicios remotos. 07/12 el usuario revisó las capturas finales y **aprobó el diseño** y autorizó commit/push a `main` (Build Release0/0, revisión de secretos, sin `design_referencias/` ni capturas). Sin deploy manual ni cambios Render/Neon/Cloudinary/DP/credenciales; el push puede activar el Auto-Deploy existente.

- `AssignmentAssetList` reutiliza consulta paginada y comparte tarjeta con Inventario. Búsqueda cancelable de 300 ms, filtros e indicadores antes de filtrar disponibilidad, carga móvil progresiva con alternativa por teclado, refresco y restauración al volver. Operaciones de custodia existentes intactas.
- 126/0/10 suite, 12 verificaciones de tamaño/motor, dos recorridos locales Chromium/WebKit 26.0 e Impeccable aprobado. Datos de prueba locales; sin commit/push. Ver `ASSIGNMENT_ASSET_LIST.md` y capturas `assignment-list-*`.

## Edición contextual de activos — 04/12/2026

- `AssetAssignmentPanel` en expediente y en resumen ocupado de Asignaciones: catálogo de persona/empresa/área/sede/ubicación reutilizado; clasificación independiente, traslado auditado e inspecciones sin cambio; transferencia/devolución separadas. Guardado de catálogo explícito. Se preserva el trabajo previo de tarjetas y no se publica ninguna fase.
- 125 aprobadas/0 fallidas/10 remotas omitidas, Build/Publish Release y EF modelo sin cambios. Dos jornadas en Chromium/WebKit 26 y 72 estados/resoluciones, más verificación de importación recuperable, búsqueda, exclusión del custodio y cancelación. Impeccable final aprobado. Informe y capturas en `ASSET_CONTEXT_EDITING.md`.

## Trabajo vigente: tarjetas de Inventario locales, sin commit/push

- Usuario aprobó corregir cartas móviles tras captura realiPhone: nombres/empresa recortados,responsableencimaflecha,barrasLibre/Ocupadofuera. UIlocalonly,conservarDesktop/business/schema/Neon/Cloudinary/DP;NOstagecommitpush hasta capturas revisadas. HEADbase74d9478 publicado es faseanterior.
- Fuente TechnicalFormPreview.razor/css:botónúnico3regiones (headerphoto48px/code/name/category,fullwidthfactsownerarearesponsible,footercompactbadges+Verexpedienteinlinearrow),sininteractivosanidados niellipsis;minwidth0/minmax0/flexwrap/anywhere. Headerflexidentitybasis12rem+cap48px apilaalcrecertexto. App.csshtmlminwidthmin(20rem,100%) evita20rem→640pxal200% rootfont. NoDesktopmarkup/stylechange;tabla1440PNGbeforeafterbyteigualChrome/WK26;1440/1920text/columns/rowheights exactmatch.
- Harnessinventory-cards-20261204 HTTPS7493PG17loopback55441/Identityficticia/memoryPNG,fixturesrenderseedlegacyficticios6definitivos (3foto/3no,3free3occupied)+1draft;no altasempresariales ni remotechanges. Longrealasset/company/fullname/category/area +X190/E150/R180/A110/C95unbroken. Before12matrix48cardsallissues;after12matrix48cards0issues/Axeviolations0/errors0 +36interactionrecords:24modalsidexact/Escapefocus,EnterSpace/touch,130/200text, draftretomar/noavailability,emptysearch,actualimage-networkfaultfallback.38extra cardinspections=86total.
- FreshImpeccablereview+deltafinalSHIPdespuésfix200%identitysqueezed+Chromiumlayoutvsvisualviewport discrepancy (rootminwidth). KnownP2outsidecardsscope:topbarglobaloverflowtext130/200documentedunmodifiedShellOverflow,no claimwholeappzoomcertified. Actualscreens inventory-cards-before/after-*,comparativasinventory-cards-compare-{mobile,tablet,desktop-table}.pngignored. MASTERINVENTORY_CARDS_RESPONSIVE_REVIEW.md. Suite119/0/10de129local/Build0/0, no newmarkupmirrortests.
- AGENTSpermanentruleaddedallmodules:individualcards/containers/text/badges/selectors/buttons/forms/modals/tables boundaries+overlap+clipping;neveroverflowhideasstructuralfix. ComparelayoutclientWidth+visualviewportnotinnerWidthalone. No physicaliPhoneclaim. DESIGN/PRODUCT/briefupdated,materialajenodesign_referenciaspreservado.
- Cierre:HTTPS7493/PG55441detenidos,ceroDBinventariocpr_*localesrestantes,JSON/screens/scriptsretained. Diffcheckcorrecto,indexempty,HEAD74d9478nocommit/push. Only3UI files+docs:TechnicalFormPreview.razor/css yapp.csssinglehtmlminline. Root/desktop/persistencemodels/security unchangedotherwise.

## Causa reproducida WebKit26: atributo inválido en primer render

- LogChromeiPhone realerrorapplyingbatch2. CompiladorRazor emitía AddAttribute("@oncancel:preventDefault") enCategories+ContextDirectoryEditor. WebKit26.0realbuild2203rechazanative InvalidCharacterError qualifiedname;WK27.2/Chromeaceptan porrelajaciónDOM. Hostantes7492conDLLpublishffa9 reproduceexactamenteCargando/disabled/globalfatalbatch2;hostafter7491sameenginepass6sizes. Wrappernativeobservasolo/rethrow,sinfaultinjection.
- Fixremove2unsupportedmodifiers;showEditorbindnativecancelpreventDefaultonce,valid@oncancelC#keepsasyncdiscardclose;nativeEscape declinekeeps/acceptcloses+keyboardfocus;contextEscapecontrolpassed. 2RenderTreecompiledregressiontestsfailedoldDLL/passednew;finalgeneratedscan0literal@attrs.119/0/10safe129suite,Build0/0,reviewship. WK26newlocalcategory+list2optionssave/reopen+photo/draft/final+assignmentrootpasses.
- RemovedforcediOSLongPollingworkaround,ALLclientsnormalSignalRnegotiation/fallback;keepSession/BFCacheguards. Oldtransport/authnotesbelowarehistoricalhypothesesnotrootcause. Evidencewebkit26-regression.result.json,webkit26-features.result.json,ignoredcategories-webkit26-before/after*. Userauthorizedfixpush;noRemoteDataCredsDPCloudinaryRenderconfig/migrations. PhysicaliPhonerecheckafterdeploynotfabricated.
- Release04/12Publish198filesnoPrivate,261repo+198packagevs8secrets0match;artifactSHA2CD6F3DCC2C114D9EEF7C07D0C28F18EE495C274F06C84B21A5A96E4EF853FD9. Hosts7491/7492PG55441stopped0localtestDBsleft,proofretained. NeedGitHEADremoteequality+publicassetdeliverycheckafterpush;no manualdeploy.

## Histórico — mitigación de arranque iOS y sesión

- UsuarioiOS26/ChromeiPhonefalla/tabletAndroidfunciona;diagnósticoURLiPhonepideacceso. Fixhardenarranqueactual:Appautostartfalse+fingerprintedclassicapp-start.js. iPhone/iPadSignalRLongPolling4authHTTPS/desktopAndroidnormalnegotiation. SessionGET/_session204activevalidatedstamp/401invalidno-store,inactive middleware401explicit. Antesdecircuito inválida→acceso+returnURL;BFCache/restoredexpired muestraacciónlogin sinborrarelDOMpendiente. pageGeneration/pagehideabort/pageshowresume/singleflight;neverBlazor.starttwice.
- LocalWebKitiphone0WS28HTTPcircuitrequestsreadycats/library6sizes,Android1WS,0JSerrorsfinal;staleinitredirectbeforecircuit/restoredpendingpreserved;category2optionssave/reopenpass;quickdraftphoto streamingfinalizationoverLPpass.117/0/10safe127suite;18sessionDPdiagtargetedpass;VMlifecycleactualsourcepass. Reviewship trasP2BFCache/inactive401fixed. NoProdDBcredsDPCloudinaryRenderconfigchange. WebSocketcausafísicanoconfirmada/nohardwarecertification. EvidenceCATEGORY_SAFARI_RECOVERY.md yexternalsafari-categories-20261203.

## Nuevo intento móvil: fallo de arranque no resuelto

- UsuarioenviócapturaChromeiPhone:globalBlazorerror+Cargandoadmin+NuevaCategoríavacía. Demuestraaf538d6nobasta;noatribuircausaconfirmadaJSimportdadoantes21catsloaded. NecesitaexcepciónactualsinRenderdashboard.
- Instrumentacióndiagnósticaenmemoria Components/SignalR/Http.Connections excepciónType+stack (nomessage/cookies/forms/connectionstrings),circuit/requestauthusercorrelation,15min128circuits5errors,endpointGET/_diagnostics/interactiveAdminownonlyno-store10entries.5tests isolation/redaction/bounds/concurrency/pre-circuitpass;locksharedregister/capture/prune. NoDB/creds/DP/Renderconfig. Nocerrarincidentehasta phoneerrortrace+fix verificado.

## Corrección Categorías/Safari — publicación autorizada

- UsuarioiPhoneSafari/iOSactual fallaURldirectaymenú,logueócuentahabitualenChromeCDP9233;noaccesodashboardRenderni logsprivados. Chrome390yWebKit27.2normalesauthRender21cats/50library/direct/internal/editorcancel/previewpass,_blazorWSalive. No remotechanges. Bloqueando descargaform-ux.q0xceuklnm.jsenbrowserRender reproducefatalglobalcircuitterminated+7buttonsdisabled21catsloaded. Esreprocontrolada,NOcausaoriginaliphoneconfirmada.
- FixCategoriesJSimportguarded,loaded/readylifecycle,initerror+retry cachebustafterfailedURL,read-onlydataretry/singleflight,disposecancel/module,4101phase/type/stack noexmessage/secrets;FormSpecElementReferencefocuslastoptionnoduplicateimport. NoAppservice/dbschema/migrations/DP/Cloudinary/creds/Renderconfigchanges. UsuarioexpresamenteordenócorregirysubirGitHub.
- LocalWebKit+Chrome20checks(faultpersistent/retryrealwithoutreload/recovered6sizes/editorEnterfocuscancel/library),0Axeviolations/overflow/pageerrors;112/0/10safeRelease,Build0/0. Logs4101localcaptured. MasterCATEGORY_SAFARI_RECOVERY.md;external safari-categories-20261203 ycapturasignoredcategories-recovery-*. No declarariPhonefísicoresueltosinretest;noexportar cookiesauth/logsprivados. ReviewfrescoSHIP.
- Cierre:Publish195files/bootJSskiaLinux/noPrivate,257repo+195publishvs8secretos0match;artifactSHA616D417EE42010FF110AA1D742379206BD96C69B7E00D23B66E90FBD2E01A41C. WebKitmobilelocalcreatecategory+select2options/save/reopenpass. Catalogselect/Cambiarreadyguardadded. HTTPS7491PG55441stopped0testDBsleft,proofretained. NoRenderlogsaccess,Nodevicecausetrace,reporthonest. Userauthorizescommitpushmainofcorrection.

## Autorización vigente — publicar registro aprobado03/12/2026

- Usuario revisó/aprobó comparativasdesktop/tablet/mobile yautoriza commit/pushmain trasBuildPublishRelease/Markdown/secretos. Esto supera el NOcommit/push de la fase local inferior; no nuevo rediseño, solo cuatro detallesmenores coherentes con DESIGN/Impeccable.
- Delta: primaryrest/focusviolet109,13,255;hoverfine/pressed63,8,127;touchnostickyhover. Editablewhite/disabledcanvas+muted+dashed+notallowed/readonlycanvas. CierreAppIconclose aria-label/titleCerrarformulario44×44 guarddirty/Escapefocus. Backdrop42%patróndetailexistentevs62%.18checks=3states×6sizes y6pointerstaterecords,0Axeviolations/overflow/errors,header/footer/unscroll;freshreviewerdeltaship. Capturasregistration-polish-* ypolish.result.json externo.
- BuildRelease0errores0warnings,PublishReleaseexterno inventariocpr-registration-release-20261203. Auditoría de secretos/candidatos/paquete y SHA final por Git; no afirmar nuevo LiveRender. Sinmigraciones/Neon/Cloudinary/DP/creds/Renderconfig;pushpuedeactivarautodeployexistente,sin manualdeploy. Materialajeno design_referencias intacto/excluido.
- CierreRelease195files,boot/JS/SkiaLinuxsinprivados;256repo+195packagefilesvs8secretos0match,novaluesprinted,noremoteconnections;artifactSHA256C4965E37E105A2B07A79F326BF4F0730B4149E5E051A0572CA50EC16C415297D. HTTPS7491/PG55441detenidosotra vez,0localtestDBs. No rerunsuitesremotas poracabado;112/0/10suite y122UIbaseprevios+18deltaactualship. CommitSHAconfirmartraspush.

## Histórico — implementación registro compacto local03/12/2026

- Usuario aprobó Build directo para UXregistro completo/rápido/edición/sharedpreview; **NO commit/push todavía**, revisión visual primero. NoNeon/Cloudinary/DP/credenciales/migraciones/reglas nuevas. Publicación de asignaciones de49cca anterior ya concluida, no autoriza esta fase.
- Fix fuente: Grid .field alineado inicio evita categoría110px estirada por bloquecódigo; simples44px; diálogo altura intrínseca fit-content/auto+maxviewport, bodyflex0/1auto, overflowclip exterior evita autofocus moviendoheader, único scrollbody. Rendererouter2cols para simples, ancho completo longtext/group/CPU/RAM/discos, móvil1col, preview mismo patrón. Desktop Control/observaciones2cols.
- Automático sininputvacío «Se generará al guardar», código asignado legible; Manualinput/definitivocodereadonlyintactos. Asteriscos+srrequiredparafinalizar sin requisitos nuevos sobreborrador. Steps3 con tabs/números, Flechas/Home/End, Siguienteprimaryright, Guardarborradorsecondary,Finalizarsoloúltimofull/quickúnico. Cerrar único guardunsaved/Escape/focus, readinessnoduplicada. El falsohintselectcategory tras elegir corregido.
- Local browser7491PG17loopback55441/Identityficticia/memoryphotos, sinUserSecretsserviciosremotos. Suite112/0/10de122. Matriz108 (5countsfull+quick+preview por6sizes+identity/control/complex), suplemento14(8typespreview/capture6sizes+numericerror+390x500),122UIunique/noAxeviolations/overflow/pageErrors; colorcontrastincompletehonesto. Tecladofocuswrap/Escapediscard/touchsynth/history verificadas;15flows agrupadosdesktop/tablet/móvil,6altasdefinitivas/fotoslocales,3RAM/3disks/3grouprows,auto/manual/editscope/history. Fresh/deltaship2P2ARIAgenericquick/gapcorregidos;matrix108rerunfinal.
- Baseline `de49cca`:desktop736→451identity110→44category736→4063fields736→672control850→766quick. Tabletidentity736→451;mobile844→575. Fullcharacteristics0/1/3/10/20=286/318/406/670/868px desktop. ComparativasPNG .impeccable/review/registration-compare-{desktop,tablet,mobile}.png, originalesregistration-before/after*. Evidenceexternal registration-layout-20261203, reportREGISTRATION_LAYOUT_REVIEW.md. DESIGN regla850 reemplazada, tokens intactos.
- Cierre: HTTPS7491 yPG55441 detenidos,0basesinventariocpr_*locales restantes; capturas/scripts/resultados retenidos. Diffcheckpasa,8archivosUI+Markdownenworktree, sinstaging/commit/push,HEADde49cca. Materialajeno design_referencias intacto. Reviewvisual usuario pendiente antes de autorizar publicación.

## Estado vigente — asignaciones contextuales reales, 03/12/2026

- Autorización posterior: migración exclusiva ContextualAssignments en test-migracion-inicial/br-flat-smoke-b4kdmosq, suite/recorridos reales y commit/push main tras éxito. **Ya aplicada**, endpoint ep-raspy-dream-b476uukh/neondb/VerifyFull; 8 Inventory+1Identity+1DP, cero pendientes, 44tablas/1437filas baseline conservadas. No repetir ni editar migración aplicada. Sin production/configRender/Auto-Deploy/credenciales/DP/limpieza/deploy manual.
- Todos los datos actuales confirmados ficticios por usuario: excepción permanente de backup completo/ensayo antes de migraciones ordinarias mientras siga solo pruebas. Mantener destino/SQL/conservación; hashes no son backup. No extrapolar a datos reales/production/limpieza destructiva.
- Suite real122/0/0; 102checksUI actuales (60recorridos+36suplemento+6delta), seis tamaños, Axe sin violaciones detectadas/overflow0/pageErrors0; reglas incompletas documentadas. Foco previo a deshabilitar/form restaurado, error worker corregido y nombres área/inspector/parent wrap; revisor fresco/delta ship. Tablet/móvil/touch/teclado/vacío/modal amplio/foto cargada/Consulta verificados;390x500 espacio reducido no teclado físico.
- Final 83→92activos/38→47fotos,9altas+9fotos (5UI+4suite),catálogos4empresas/6personas/2áreas/1categoría;44tablas filas anteriores preservadas,countersmonotonic,Identity/DP/historiales exactos. Suite repetida justificadamente tras fixOwnerArea navegación antes de snapshotcustodia: regresión asignar/cambiar/retirarárea,122/0/0final. No reescribir snapshots anteriores de prueba. Manifiesto externo contextual-neon-20261203/fixture-manifest.json, prefijoVALIDA_CTX_C1AF1B52,Cloudinaryfolder asignaciones-contextuales-20261203. No limpiar ni publicar artefactos privados.
- Render compatibility tokenDP descifrado con CAB/llavero existente/readonly/DisableAutomaticGeneration;0writes0variablesnuevas obligatorias, health204/acceso200/boot200; no dashboardprivado ni SHA Live certificado. Master CONTEXTUAL_ASSIGNMENTS.md; cifras locales112/0/10+72checks son históricas separadas. SHA final solo tras Git push verificado.

## Histórico — implementación contextual local

- Usuarioaprobóempresas/personas/áreas/departamentos/inspectoresinline, nombre mínimo, área/departamentoopcionales, inspecciónopcionalexplícita, mismaempresa checkboxsin sobrescribirexistentesdiferentes yclasificación+custodiaatómicas. No volverapreguntar ni inventargenéricos. Nuevamigración20261201210110_ContextualAssignmentspreparadaSQLrevisado,noNeon/production/Render/credenciales/DP/Cloudinary/limpieza/commitpushdeploy.
- BackendExecuteWithClassificationAsyncunTX/rowlock/revisión/custodiaesperada/hashrecibo+audioperación, una revisión,PKparcialunaactiva;rollbackreal fallaudiotoría despuésdeinsert/updatecomprobado yretryidem.Classifyindependientecontinúa. CatálogospropioSaveDirectoryexplícitoconpersistencianotificada,sugerenciashomónimos/Usarexistente/confirmarparaotros,sin fusiónni habilitaciónsilenciosa. ElegibilidadpersonaIsActive+CanReceive, organizacióndesconocidanulla;historiaWorkArea/Deptnorellenableluego.
- UIAssignmentsflujoúnico;unmodalcompactoContextDirectoryEditorconpilaWorker→Area→Dept preservadatos/foco/savecancel yactualizaselecciónantesdecerrarparaevitarrace;nombreslargoshelperwrap,móvilaccionessticky,erroresinline/enpieyfoco. Inspeccióncheckboxfalsedefault,personanopreseleccionada,noEquipmentInspectioncuandooff.Opcionalshared/nota/conciliaciónenadicionales.Fotoinicial/expedienteamplio/LibreOcupadointactos.
- Tests112/0/10de122,8nuevosContextualAssignmentTests,SQLcomparedEF/executedtwice,legacyrelationships preserved,no seed,Downrejectnullableused. AjusteregresiónSimplifiedExperienceaplicamigposteriorantesconsultarmodeloactual.Memfotos/cuentaslocalesPG17loopback55441, UI72checks(30desktop+30mobile+12supp)6sizesAxe0overflow0pageerrors0. Testfalloauditoríaharnesslocal víaUIconretenciónvalores,noparcial,racewinner/reintento,roles/reuse/inspector/opcionaldepsedit/completarluegohistoria.
- Paired83acopylocalhost7483/new7481:goalnewcompany+newworker+firstassign14→5clicks6→2fill10→0select2→0viewchanges4→0catalogselections,desktop6.816s→3.728s/mobile7.754s→3.776s(tiemposdeguion,not human,auth/setup/screensexcluded). DocsCONTEXTUAL_ASSIGNMENTS.mdmaster;ASSIGNMENTS/BUSINESSRN119/RN134-136actualizadossinarea/deptobligatorio. RevisorImpeccabledeltaSHIPP2erroroffscreen/namesclippedresueltos;DESIGNtokenspreservados. Capturasassign-context-*ignoradasycomparaciónassign-compare-*;directorioexternocontextual-assignments-20261201.
- Cierre112/0/10suitefinal,Build0/0Publish193archivos/boot/JS/SkiaLinux sinprivados,EFmodelo actual,hashSQL0E393C1C07DAD29CB3C695BC8D7F9FAF04C0C0218D8798EA642D7F5521D9348D,secretScan254textosvs8secretos0match,detectorfinal[]. Hosts7481/7483+PG55441detenidos,ceroDBinventariocpr_*locales;TRX/capturasJSONretenidos. SóloCleanupDBsdesechables,ningúnfixture/fotoremoto. NoStageCommitPush.NuncaaplicarContextualAssignmentsaNeonsin autorizaciónnueva.

## Recorrido publicado de asignación solicitado —01/12/2026

- Usuario pidiócrear equipo/empresa/responsable y asignar **en navegador** para comprobarfricción. TitularloginhabitualChromeperfilprivadoCDP9228;todo porUIRender, noSQL/APIs de escritura/código nuevo. Resultadoasignadoreabierto y expediente/fotocorrectos:EQ-00007/id198e4417-cfae-4bf3-83de-ffff9b3438b9, nombrePRUEBA_ASIG_UX_9EF83F1C · Laptop ficticia de recorrido, Ocupado.
- Empresa ficticia19e68b74-31b7-41f0-915e-85a116908149 elegidapropietariayusuaria;áreafd9846e8-3a26-4ca7-8f86-7cd6209ded27+departamentonuevoficticio;responsable45b50414-3ca2-4e33-bdfa-e49bc41d6b86;inspectoracd60502-e3ce-41be-a11c-82f71719813b (sinrecepción/sinárea). Inspectorpuedesermismocustodio;secreóotroparaprobaralta.Todo conprefijoPRUEBA_ASIG_UX_9EF83F1C,codautoEQ-00007,sinteticphoto/notascondicionessimuladas,no entregaempresarialreal. Conservarfixtures/imagen/custodia,sinlimpieza.
- Errorrealtrabajador«Para recibir equipos el trabajador necesita área» yárea«Seleccione el departamento del área». SelectoressinCrear/Editar, buscarresponsableinexistentesinrecuperación, cadena departamento→área→trabajador, empresaigualseleccionadadosveces, guardadoclasificaciónseparadoasignación.43click14fill16selectinstrumentadosincluyenerrores/reintentos,no baselineeficiencialimpio.Algunosesperasguionseajustaron,no tratarlocomofallospersistencia.
- InformeASSIGNMENT_USABILITY_REVIEW_20261201.md;capturas/estadoexternoassignment-ux-review-20261201conACL.Tareaactualsolopruebaydiagnóstico,nuevasmejorasnoimplementadas/commit/push/deploy/migración/DPcredencialesni cambios de activos existentes.Chromequedaasignaciónguardada. Siguientemejorarecomendada:alta/editcontextual yflujoEmpresa→Responsable→Confirmar, revisandoreglasdeáreasantesdecambiarlas,noagregardatosorganizativossupuestos.

## Validación real UX y publicación autorizada —01/12/2026

- Usuario autorizó exclusivamente SimplifiedInventoryExperience20261201144321 enbr-flat-smoke-b4kdmosq ycommit/pushmainsi éxito;no production/configRender/credenciales/DP/limpieza/nuevasfuncionalidades. **Migración ya aplicada** alendpoint ep-raspy-dream-b476uukh/neondb/VerifyFull:backup42tablas1180filas3secuenciasrecuperadolocalexacto,postflight44tablas3triggers64reservasiniciales0pending. No repetir.
- EjecuciónSQLcontentsha9D58233503C029776F96B96B5113538C4698ABB8D3CBCE2FC3E85C16E18C0F61sinBOM;rawfileBOMsha751111074308085BAD626A64E31646E1845B9E75E01C7B3ABC8975C42B13266D. Backupsha5DF1674C6A7AA720A310ADD3303CADD29EC2F95340B7B7E9189658D16CF47EF0. Primerapplytimeoutrollbackcomprobadohistoryantesretry;segundocommitpass,postflightindependiente.
- SuiteRelease**114/0/0** conoptinsrealesautorizados+local55441.8autosconcurrentesdoscatsprefixUX3FACFC0,manual00001ocupado,manual/autocarrera00010undueño,retiesidempotentes/rechazosinphoto. Finalalloriginal44tablesrowspreserved(countermonotonicexception),Identity/security/migrationhistoriesexact.65→81assets30→36photos13→19cats,16fixtures(10draft6final)nopurge.
- HeadedChromeUI7475Neon/Cloudinaryreal:tagVALIDA_UX_UI_9465708E,desktop/mobile5fieldsnoids,optionsEnter,renameoriginalKeyconserved,copia,auto/manual/borradorrecuperado/photo/detail.42click20fill7select0keyseach;84checks=14states×6sizes,Axe0overflow0pageerrors0.6newauthenticatedphotosfolderinventariocpr-pruebas/usabilidad-20261201versionhashdownloadchecked. ExternalmanifestALLIDsux-neon-validation-20261201;reportSIMPLIFIED_UX_NEON_VALIDATION.md.
- Rendercompatpass:health204/acceso200/boot200,remoteantiforgerydecryptsexistingauthorizedDPkeyringApplicationNameInventarioCPR+CAB,connectionreadonly/DisableAutomaticGeneration/0writes;nonewmandatoryenvvars,configruntime/DP/Cloudinary/Identitycodeunchanged. No exporteddashboardsecretsorconfigchanges;compatiblecontract/schema. No manualdeploy.
- AGENTS permanentusabilityruleadded:everyfeatureactualuserbrowserjourneysdesktopmobile,manualfieldsclickscrollcomparison,automatictechnicalids,localerrors/contextualfocus,Impeccablemandatory;tests/Axenotsubstitute;honeststates/fixturescope. FreshreviewrealshipP0P1none,2P2followupsnotnewfeatures. Local104/0/10+62checks are separatehistoricalphase. CommitSHAresultreportedafterpushverification;nocurrentclaimpublishedbeforeactualpush.

## Implementación vigente — simplificación UX local01/12/2026

- Usuario aprobóimplementar mejoras enteras, automático+manual decididos, no volverapreguntar. **NoNeonmigraciones/production/commit/push/despliegue/limpieza/credenciales/DP.** HEADpublicadoc29a50a;worktreeUXnuevo noautorizadopublicar. Antesdeesta fase hayUSABILITY_REVIEWy1borradorremotoidentificado; no mezclarconfixtureslocales actuales.
- SIMPLIFIED_UX.md master. Servidorautogeneracategoría/campo/opción/grupo/biblioteca, preservekeysold, collisionsuffixed/locks/PK, clonecommandforreceipts. Nuevocódigoactivo defaultauto desdeUI; AutoGenerateCode conserva legacyJSONfalse; prefixcategorynullable/generalconfigDefaultCodePrefixEQ; UPSERTcounter+permanentledger/backfill/triggers, manual alto watermarks, sinCOUNT+1/no reuse/renumeración. Newmigration20261201144321_SimplifiedInventoryExperience.sqlpreparedonlysha751111074308085BAD626A64E31646E1845B9E75E01C7B3ABC8975C42B13266D.
- CategoryUIeditorcontextual(native dialog)/previewnombre-tipo-opcionesEnter/unidad/required; advancedtechnicalreadonly. Categorymobilecompactname+change, cataloghidden/searchaccessible. Librarydescription/type/unit/options/usage/filter,no mergebyname. Dirtynavigation/cancelconfirms;realdiscardrestorespersisted. Loadreadywaitstoloaded/busydisabletabs; auditfetchdoesnotresetpreviewrowsafterediting.
- Auto/manualassets mantieneEQ_1/prefixnewonly;codeallocatedonlyexplicitdraftsave. FullformSiguienteonlyrequirescategory, code/namependingallowed; no autosave; footerreadiness/Ir a fotografías. Quickwinningheight850px notlate28rem. Detalle del activo/Características; no emptycomputerfactsforLlaves, historicalrealvaluesretained. Numericformatconcise/esdecimal.
- Finalbackend suite104/0/10 de114 withfourloopbackoptins,7newSimplifiedExperienceTests;actualSQLcomparedEF/executedtwice,oldEQ_1+formattedEQ-00047preserved/watermark. Sourcehistoricaltestsstartoldschemainsteadofdowngradepopulatedledger. Fullbrowserdesktop/mobile43click21fill7select0technicalIDs each, codeauto+manual/photo/draftresume4localassets.62checks=14journey+42matrix+6final, Axe0overflow0errors0,6sizes, syntheticmemoryphoto/PGIdentitylocal noexternalcalls.
- Likeforlikebeforec29local7473vsafter7471:createcat+5fields+2options+edit+preview+duplicate21→18clicks20→11fill9→0IDs;45→33totalactions. Mobileeditor907→475pxinpairedsmallcatalog;remoteprior2175notdirectspeedcomparison. FreshreviewshipafterP1autoNext/P2CSSlatefixed;documenterDESIGNtokenspreserved. Newsource/docsonlyworktree;noDataProtectiondifforappliedmigrationedits. Evidenceexternal simplified-ux-20261201, baselinesource simplified-ux-before-20261201, captureignored ux-*.
- Cierre:104/0/10suitefinal, Build0errores/advertencias ypublish193archivos conboot/form-ux.js/SkiaLinux ysinprivados, EFmodelo sinpendientes localesrespecto nuevaMigración,gitdiffcheckpasa;DP/appliedConfigurablemigrationnodiff. Hosts7471/7473yPG5432detenidos,ceroDBinventariocpr_*locales. Capturas/TRX/JSONconservados,fixturelocalcleanupsolo,Neon/Cloudinary/Rendernocambios. ResumenSIMPLIFIED_UX.md.

## Recorrido real de usabilidad —01/12/2026

- Usuario pidió abrir navegador, modificar características de Laptop, crear categoría «Llaves» (confirmada) y detectar trabajo tedioso, especialmente códigos. Titular inició sesión normalmente en Chrome. Se actuó por UI publicada, sin API/directSQL/configuración/credenciales/deploy ni cambios funcionales de aplicación.
- Llaves creada codeLLAVES/id3e9a8014-cce8-4a78-aae9-d341285ce78a con4opcionales:accesoText/tipo_llaveSelect4opciones/copiasInteger min1/maestraBoolean. Laptop4230a4b0-7421-4433-a7d9-868292467c82: ayudaMarca agregada ypantallaNumberpulgadas opcional. Persistencia comprobada reabriendoUI; no valores de activos anteriores modificados.
- Guardar borrador sin código SÍpermite incompleto: dejó1borradorUX b5ed4821-e111-4179-88f7-59afeb650470 «Llave de oficina — recorrido sin guardar»; pese al nombre,síguardado, nofinalizado/sinfoto/noelim. No repetir alta por el timeoutdelharness que esperabaerror inexistente.
- InformeUSABILITY_REVIEW_20261201.md:9clavesmanuales para1categoría/4campos/4opciones; editoralpie distante, móvil editor~2297px, biblioteca49opciones/20etiquetas/29duplicadas,7atributosficticiosLaptop, erroreslejanos/vocabularioinformáticoenLlaves. PropuestasautoIDs/codeactivo sugerido+manual, edicióncontextual, móvilselectorcompacto, biblioteca reconocible, datosprueba solo limpiezaautorizada.
- Impeccablecontextyaejecutado01/12,2revisoresindependientesA/B,heurística22/40,detector[],14muestrasaxe0violacionescon8incompletascontraste/22ocurrencias,6tamañoslayoutsin overflow. No cambió interfaz/tokens. ChromevisiblequedóLlavespreview; perfilCDP9228solo127.0.0.1 externo conACLrestringido. Informe de auditoría no se commit/pusheó; noimplementarpropuestascomosin autorización nueva.

## Publicación GitHub autorizada — 01/12/2026

- Usuario autorizó commit/push a main del módulo revisado, migraciones/tests/Markdown. Tras informar ausencia de acceso privado Render y consultar Auto-Deploy, indicó subir directamente a GitHub. No afirmar compatibilidad de variables Render inspeccionada; no cambiar configuración ni desplegar manualmente.
- BuildRelease previo al commit correcto0errores/0advertencias, revisión de secretos y Git obligatorias. Sin cambios Neon/datos/fotos/credenciales/funcionalidades; design_referencias/ajeno excluido. El resultado/SHA se confirma tras push y comprobación del remoto; los estados sin autorización siguientes son históricos.

## Preparación final vigente30/11/2026 — sin autorización de publicar

- Usuario aprobó107/0/0 y pidió cierre/revisión/prepararRender/limpieza segura/documentación. **No commit/push/despliegue, production, eliminación datos/fotos, cambios de secretos ni funcionalidades nuevas**. Esta instrucción supera autorizaciones históricas de publicación.
- AuditoríaREADONLY actual:42tablas/1145filas,64activos/30fotos,6Inventory+1Identity+1DP,cero pendientes/modelChanges/triggerdeshabilitado y baseline conservado. GitHubmain yHEADfb40096 confirmados gitlsremote. Renderpublic204/200/200/categorías302; dashboardSHA/Environment no inspeccionables (sin API/sesión; ghportable sin loginAPI, intento credencial existente no disponible).
- Prueba binariofb40096 aisladoREADONLY: lectura básica antigua/nueva pasa, fichaA20defs/12nuevasmalinterpretadascomoescalares. **No rollback operativo/escrituras con esa versión**; ventana sin escritores/corrección hacia adelante compatible, conservar esquema/DP, noDown.
- BuildRelease0/0yPublish190archivos conbootBlazor/SkiaLinuxy sinprivados, NuGetsinvulnerabilidades conocidas. Scanpatrones233textos iniciales4falsospositivos/placeholders y comparación8secretos locales sincoincidencias. Repetirscan trasdocs; Docker no disponible. No repetir107tests persistentes (creanfixtures) para esta preparación.
- Neonrotaciónya confirmadaresuelta17/11; no repetirconfiguraciones/rotaciones. Cthumb706B371E6580DDE62ED067080A555A62ED6E8388,AthumbDAEB96A2C56AE47583DD48D86E1ABF081E524B6B,BthumbD501CEE94D9D67649183E7514A5C9F187B09C20A,vigentes/privada. Renderdebecontrastarsolo diferencias manualmente sincontraseñasporchat.
- TEST_DATA_INVENTORY_20261130.md consolida59pruebas/5EQporconfirmar,6empresas,22trabajadoresficticios/4dudosos,6catsficticias/5compartidas,30fotos(29pruebas/1EQ-5),34reservas/4sinrecurso. APIreadonly30/30versionesbien/siete carpetas; no barridogeneral. LimpiezapreparadaTEST_DATA_RETIREMENT.md, noejecutada/noensayopurga; snapshotactualnoesbackupnuevorestaurable. TodoID/relacionesprivadosen forms-neon-validation-20261130/release-fixtures.private.json yrelease-snapshot.private.json; fks/recursoscloudexternos.
- RunbookDEPLOYMENTyRELEASE_READINESSactualizados: falta contrastardashboard/destino/ventana/backupyautorizacióncommitpushdeploy, despuésloginWSS/fotos/reinicio/dispositivofísico; destinoempresarialycatalogos/fixturesrequierendecisióntitular. No cambios de datos o configuración remota. Material design_referenciasajeno no tocar.

## Publicación posterior de categorías autorizada

- Después del resultado real99/0/0 y162checks, el usuario solicitó **«subilo»**. Se publica a main el módulo/documentación revisados y se comprueba evidencia pública de Render, excluyendo secretos, respaldos, capturas y design_referencias. No repetir migraciones ya aplicadas ni cambiar variables, credenciales o production; ninguna limpieza de fixtures. El resultado de push/despliegue se informa después de comprobarlo; los estados «sin publicar» siguientes corresponden al cierre de validación previo.

Última actualización: 2026-11-30

## Validación real vigente: fichas completamente configurables

- Autorización posterior permitió exclusivamente ConfigurableCategoryForms y pruebas/fixtures en test-migracion-inicial. **20261130165025_ConfigurableCategoryForms ya aplicada**, branch br-flat-smoke-b4kdmosq/endpoint ep-raspy-dream-b476uukh/VerifyFull. Respaldo40tablas/866filas/3secuencias recuperado localmente; postflight42tablas/4triggers/cero pendientes. No repetirla ni modificar migraciones aplicadas.
- Suite Release **107/0/0**, navegador132checks únicos/42funcionales, seis tamaños, Axe0/overflow0/errores0 con Neon/Cloudinary reales desde HTTPS7467. Biblioteca Tono v2 aplicada soloA/Bv1, ocho tipos y grupos, bloques ocultos conservados, copia, reclasificación con IDcustodia exacto, transferir/devolver/filtros y activos/borradores anteriores sin guardar. DP2claves descifradas y roundtrip entreprocesos sin generación.
- Comparación final42tablas: ninguna fila previa perdida/modificada; Identity/security/historial sin delta. Activos61→64, fotos27→30, categorías9→11. FixtureUI VALIDA_FICHA_14B2A240_01=32ecb46b-c08f-4a0b-bfa8-d11294b03f7b finalB/Libre; regresiones PRUEBA_6e938ab5bd0e=eeca47a7-8040-43fb-9da1-c906411ca805 y REG_SIMPLE_META_84584759566d=84584759-566d-4f0f-84e9-d3aa6c138f80. Carpeta inventariocpr-pruebas/fichas-configurables-20261130. Conservar todos.
- Impeccable revisor ship, P2solapamiento códigos largos corregidoCSS, seis recapturas y revisor delta ship; detector[], DESIGNtokensintactos. PublishRelease/boot/EFmodelo correctos; host7467 y PG55441 detenidos. Informe exacto CONFIGURABLE_FORMS_NEON_VALIDATION.md, evidencia externa forms-neon-validation-20261130 con TRX/manifiesto/delta195filas30tablas privados. No commit/push/despliegue, production, limpieza ni cambios credenciales/DP; HEADfb40096 sigue publicado. Cámara física/Safari/Rendernuevo no certificados.

## Histórico de implementación local previo a la autorización remota

- Usuario aclaró que quiere diseñar TODA la ficha específica, no campos extra encima de Computer/General. Plan/Build aprobados sin nuevas preguntas. Nueva categoría vacía; Marca/Modelo/Serie y Procesador/RAM/discos/SO se agregan desde administrador, con adaptadores al almacenamiento actual. Nombre/perfil ya no controlan render, validación o reclasificación.
- Permitida biblioteca versionada con aplicación POR CATEGORÍA explícita; grupos de UN NIVEL normales/repetibles; duplicar toda configuración sin activos/valores. Roles Administrador/Sistemas escriben y Consulta lee. Requisitos específicos solo si configurados; foto y datos generales/custodias/LibreOcupado conservados.
- En esta etapa histórica solo se permitió READ ONLY y pruebas locales; ConfigurableCategoryForms quedó preparada. La autorización/aplicación y resultados posteriores se registran arriba; las prohibiciones de publicación/production/limpieza/credenciales/DP permanecen.
- Modelo: CategoryAttributeDefinition amplía ControlKind/GroupKey/repetición/límites/LibraryId+versión. Dos tablas nuevas characteristic_library_revisions(jsonb administrativo, no hechos) y asset_characteristic_group_rows(OccurrenceId estable por snapshot). AssetCharacteristicValue añade GroupRowId/FKs compuestas e índices filtrados; hechos siguen tipados. Biblioteca inicial7adaptadores y simples anteriores, backfill explícito de controles existentes para categorías antiguas; ninguna regla automática para categorías nuevas.
- CategoryService.FormLibraryService permite crear/versionar/reusar/aplicar, configurar por categoría, copiar fichas sin bienes. GroupSpecs se validan sin scripts ni grupos anidados; historial/definiciones/opciones/filas inmutables. Bind valida identidad/tipo/unidad/duplicados y dependencia Modelo→Marca explícita. Clone/reorder conserva todos metadatos. Colisión de claves builtin_* previas detiene migración para revisión, no omite campos.
- ConfiguredAssetFields compartido para preview/rápido/completo/edición; FormSpecificationEditor compartido para biblioteca/ficha/grupos. No IsComputer en controles. SpecificFieldWrites restaura campos/bloques no tocados/ocultos y valida dirty adapters contra configuración. Finalización toma todos los activos guardados del borrador, no solo dirty del último reopen; test de marca/RAM reabierta pasa. Conserva series/slots/posiciones y TechnicalAttributeValue viejos. SpecializedHistory permite consultar información anterior desactivada; HistoryAsync etiqueta grupo/fila.
- Reclasificación acepta datos simples/grupos del destino por renderer compartido y no bloquea por perfil; requisitos de adaptadores deben tener datos conservados. Config técnica nueva mantiene categoría de sus definiciones históricas al necesitar copiar atributos viejos. No cambia código/ID/fotos/custodias/empresas; pruebas previas y nuevas conservadas.
- Suite final local Release **97 aprobadas/0 fallidas/10 omitidas de107**, ocho ConfigurableFormTests: vacío/tres campos/bloques posteriores, hidden RAM/metadata conservados, biblioteca independiente/copia, borrador reabierto, grupos normales/repetibles/filas, validación/roles/controles desconocidos, reclasificación y upgradeSQL idempotente. Tests anteriores adaptados para configurar bloques explícitos, no para reactivar perfiles. Test compara el SQL revisado con EF y ejecuta archivo dos veces. Sin opt-ins Neon.
- Browser local HTTPS7465/PG55441/Identity ficticio real y storage fotos memoria: **78checks (60+18)** en seis tamaños, Axe0/overflow0/pageErrors0, UI creaLaptop vacía, soloMarcaModeloPantalla, foto+final, añadeRAM/discos/two modules/two drives, biblioteca/grupo repetible yvalores30/50, desactivaRAM,duplica sin activos, grupo normal1fila/reclasifica con grupos/fecha/copias ypreserva15.6origen+16GB, Sistemas/Consulta/tacto. .impeccable/review/forms-* y2JSONs ignorados; TRXconfigurable-forms-final fuera deGit. No servicios remotos/cámara física.
- Impeccable cargado/context/craftfloor/Operate; detector[]. Revisor pidió seleccionar subsección aria-pressed y quitar estiramiento de biblioteca: resueltos/ship con recaptura60. Suplemento18 pidió recapturar historia expandida;6 capturas reemplazadas y suplemento ship, no inflarconteo. Documentador actualizó prosa DESIGN sin cambiar tokens. No regenerar sidecar ni actualizar skill comoefecto. Docs CONFIGURABLE_FORMS.md/CONFIGURABLE_FORMS_SCHEMA.md.
- Cierre: hostlocal7465 y PG55441 detenidos, cero bases inventariocpr_* locales remanentes; fixtures remotos no tocados. PublishReleaseaislado correcto conbootBlazor y sin certificados/configuración privada. EF HasPendingModelChanges=false con factoríaficticia. AppliedDynamicMigration/designer/SQL y DP sin diff. No cambios de staging/commits; HEADfb40096. Evidencia externa configurable-forms-final.trx y browser/result.json+supplement.result.json. No borrar design_referencias ajeno.

## Validación real de categorías — completada, sin publicar

- Usuario autorizó solo20261127183955_DynamicAssetCategories en test-migracion-inicial/br-flat-smoke-b4kdmosq. Guardas comprobaron endpoint ep-raspy-dream-b476uukh, VerifyFull, histories4previas/única pendiente; Auth/DP sin pendientes. SQLsha03B2BD644A877E54CEF089B18ED4C2A300BCA6BB8C7481A3AEC9CE1FB870F34C. PostgreSQL remoto18.7; no conexión NeonDirect/production.
- Respaldo lógico consistente36tablas/574filas/3secuencias +esquemas EF previos, restaurado y comparado localmente con constraints/nulabilidad/índices/triggers; shaEBC8FD571D36F7DE88C335D222C949E24DE53DBDA85DD0BFDAE7E3A722A65B1F. DiferenciasPG18/17 de catálogoNOTNULL normalizadas por nulabilidad real; timezone fijoUTC. Ningún trigger remoto desactivado. Apply en tx con locktimeout5s/sentencias90s, datos sin drift y preservación antesdelcommit; postflight40tablas/12triggers/cero pendientes/ceroseeds.
- UI HTTPSlocalhost7461 contra Neon+Cloudinary reales; cookie controlada desde cuenta existente readonly, DPefímero solo transporte. No passwords nuevos ni cambios de roles/llavero. Prefijo **VALIDA_CAT_32DA957C**, cuatro categorías General creadas desdeUI,8tipos cadauna, límites/unidades/opciones/obligatoriedad/preview/orden/editado. Sillas luego recibió opcional+obligatorio, campo/opción inactivos y renombre conIDestable; definitivo previo editó sin bloquear ni perder valores. Cuatro activos generales con fotografías ilustrativasJPG reales +dos computadoras de suitePNG, todos definitivos confoto.
- Suite Release completa **99 aprobadas/0 fallidas/0 omitidas** (TRXcategories-neon-release). Browser **162checks responsive**, Axe0/overflow0/pageErrors0,35checksfuncionales distintos. Clasificación de4generales, asignar/reclasificar/transferircompartido/devolver, filtros4=4+0 yEscritorios2=2+0. Comparación antes/después de reclass prueba mismoIDexacto de custodia, código, foto/principal, empresas/área/ubicación; origen/destino en2snapshots.5intentos incompatibles rechazados sin mutación. UIComputer32GB/CPUavanzado y2borradores anteriores reabiertos sin guardar, visorcontain/Escape/tacto/Consulta controlada aprobados.
- Dos correcciones necesarias enTechnicalFormPreview: nombreaccesible de foto durante carga y tarjetas móviles con nombre nativo+acciónsr-only. Detector[],reviewerindependiente **ship**,ambasresueltas; DESIGNsolo prosa. HelperRemotePhotoFixture revisa schemarevision del borrador antes de finalizar y admiteenvINVENTARIOCPR_VALIDATION_PHOTO_FOLDER paraaislar recursos de pruebas. No cambia requisitosni DP.
- Auditoría final40tablas anteriores conservadas,55activos/21fotos originales intactos. Totales61activos/27fotos:6nuevos/6fotos,4categorías,5snapshotsgenerales/35valores/13selecciones,52definiciones adicionales/36opciones,67operaciones auditadas,2custodiasnuevascerradas. Identity/DP/historial sin cambios;2clavesdescifradas/protectunprotect en2procesos congeneración deshabilitada/cero escrituras.6fotosnuevas y4históricas leídasprivadas conhashcorrecto. NoShadowbusinessseeds.
- Generales: SILLAS_01=8e78d265-3ec5-4fb0-a192-fdbe83ba084e (categoríafinalEscritorios,códigoigual), ESCRITORIOS_01=06abe81e-7513-4398-9426-f7ee9b7fded2, HELADERAS_01=ff5624ac-735d-4915-963d-cba6135bfad2, AIRES_01=abe43f20-c551-4db7-84a4-521fb8dd8e9d. RegresionesPRUEBA_0422637023fa=6cbd1d62-a3d3-4ba4-a799-3898049ee74f, REG_SIMPLE_META_708a1b41fbc3=708a1b41-fbc3-4623-8810-bc2e84f11d0a. No mezclarconlos9fixturesanteriores.
- Manifiestos/backup/cookies privados en C:\Users\jose1\AppData\Local\Temp\opencode\categories-neon-validation-20261127; fixture-manifest.json(public_id/version/hash/IDs), fixture-rows.private.json(todas adiciones), before-reclass.json, photo-sources.json. Capturas ignoradas .impeccable/review/categories-neon-* ycategories-neon-final-results.json. Fotos ilustrativasUnsplash, no evidenciadepropiedad/cámara; Aires usaentorno técnico. No borrarporprefijo/carpeta ni actuarcontra Laptop para retirar regresiones. DYNAMIC_CATEGORIES_NEON_VALIDATION.md registra alcance,correcciones,limitacionesylimpiezapendiente.
- **No commit/push/despliegue, migraciones adicionales, production, limpieza o credenciales cambiadas.** Nueva UI no está publicada enRender; validaciónfuehostlocal. Prohibicioneslocalesanteriores se levantaron solo para estaautorización específica, no paraotras ramas. ÚltimoHEADpublicado8013c49 permanece.
- Cierre de validación: HTTPSlocalhost7461 y PostgreSQLlocal55441 detenidos; cero bases inventariocpr_* locales remanentes. Fixtures de Neon/Cloudinary conservados. El respaldo previo de36tablas no sustituye una copia actual de40tablas/archivos para una futura limpieza. Build/publish final correctos; bootBlazor presente; no diff de código DP; git diff --check sin errores (solo avisos LF/CRLF).

## Trabajo vigente: categorías dinámicas implementadas localmente, sin publicar

- Usuario aprobó plan/Build: configurar cualquier categoría y ocho tipos desde UI, límites numéricos/texto, preview simple, Computer completo/General sin informática. Administrador y Sistemas administran; Consulta lee. Nuevos obligatorios sin bloqueo retroactivo; reclasificación separada. No volver a preguntar decisiones resueltas.
- **No Neon/production, migraciones remotas, commit/push/despliegue ni cambios DP.** Publicación anterior de empresas: 8013c49efac26fe692ed7be9c33345235f655a1b, push y recursos Render comprobados el17/11. Esa autorización no cubre esta fase.
- CategoryService partials CategoryService/CharacteristicValues/Reclassification y contratos; EquipmentCategory añade Code/Description/Icon/IsActive/Revision. Definiciones existentes amplían ocho tipos/metadata/límites. Cuatro tablas: category_attribute_options, asset_characteristic_revisions, asset_characteristic_values, asset_characteristic_selections. Identidad lógica CategoryId+Key; opciones por clave/revisión; valores escalares tipados + FKs de opciones. TechnicalConfiguration/TechnicalAttributeValue históricos no se convierten ni borran.
- Migración **20261127183955_DynamicAssetCategories**, SQL DynamicAssetCategories.review.sql generados --registration-design-only. Backfill CAT-GUID solo en categorías, jamás en códigos de activos. Triggers: historia inmutable, tipo/rango, cardinalidad diferida, no añadir a snapshot confirmado y código/perfil estable. Solo PostgreSQL local, SQL idempotente repetido dos veces, EF sin cambios de modelo pendientes. No arrancar código nuevo contra esquema remoto anterior.
- UI /categorias Datos/Características/Vista previa, conteos definitivos/borradores, opciones y orden Subir/Bajar atómico. CharacteristicFields compartido preview/registro; límites avanzados progresivos. CategoryId/perfil de servidor, compatibilidad de claves antiguas, registro rápido/completo y foto obligatoria conservados. Etiquetas generales Activo; expediente amplio, no lateral. Iconos seguros AppIcon.
- Snapshots generales separados de técnica. Opciones/campos inactivos y valores fuera de límites nuevos siguen históricos si no se editan. Nuevo obligatorio no bloquea otras ediciones; falso booleano distinto de vacío. Reclasificación conserva código/ID/fotos/empresa/custodia activa, archiva origen y exige destino; mismo perfil y sin TechnicalAttributeValue antiguo sin mapeo. Modelos comerciales conservan nombre/marca/catálogo origen.
- Suite Release final local **89 aprobadas / 0 fallidas / 10 omitidas de99**, diez DynamicCategoryTests más asignaciones y registro/DP previos. Opt-ins locales solo loopback postgres/bases aleatorias; Neon deshabilitado. Test script de asignaciones verifica su propia migración sin exigir ausencia de futuras; fixture Laptop expresa perfil Computer ya vigente. Retry exacto del borrador, backfill/renombre y técnica oculta cubiertos.
- Chromium + Identity/PostgreSQL locales: **60 checks (54+6), Axe0/overflow0/pageErrors0**, crear categoría/ocho tipos/límites/listas/preview, General sin CPU, PNG procesado en storage memoria, finalizar/reabrir, desactivar campo, Computer16GB, Sistemas/Consulta y tacto sintetizado. Reclasificación web completó destino obligatorio, confirmó, conservó código/origen y foco. No Cloudinary/Neon/Safari/cámara física. Capturas .impeccable/review/categories-*, JSON ignorado; harness externo C:\Users\jose1\AppData\Local\Temp\opencode\dynamic-categories, localhost7455/PG55441, sin User Secrets.
- Impeccable skill/context/craft-floor/Operate consultados; detector[], revisión independiente **ship**, alcance fuentes/capturas. Delta de readiness en Categories.razor (controles deshabilitados hasta primer render interactivo) resuelto/ship, con seis capturas de reclasificación aceptadas. Transacción/custodia activa en tests; reclasificación también web. Documentador actualizó prosa DESIGN sin tokens nuevos; sidecar desfasado anterior no se regeneró. Uso DYNAMIC_CATEGORIES.md, esquema DYNAMIC_CATEGORY_SCHEMA.md, cantidades/analítica futura documentadas. Build/publish Release con boot Blazor correctos; fase no publicada.
- Cierre: host local7455 y PG55441 detenidos; cluster nuevo sin bases inventariocpr_* remanentes. TRX final dynamic-categories-final.trx; reportes browser.result.json y reclassification-browser.result.json fuera de Git; imágenes/JSON de evidencia ignorados. No tocar design_referencias (trabajo ajeno). No secretos en publish; no cambios de modelo pendientes; no nuevas conexiones/operaciones remotas.

## Histórico: publicación de empresas autorizada y completada (2026-11-17)

- Tras el informe, el usuario pidió «desplegar» y respondió **Sí, commit y push** y **Sí, todo confirmado** a las preguntas sobre destino Neon/DP test-migracion-inicial, certificados C+A/B y resolución de la credencial expuesta. Confirmación del titular, sin inspección del dashboard por el agente. Publicar módulo/documentación revisados en main, excluir secretos/respaldos/capturas/design_referencias y verificar evidencia pública de nueva versión.
- No hay Render CLI, API key o deploy hook configurados en el entorno del agente; la subida puede activar el auto-deploy existente. Distinguir push confirmado de despliegue servido. No cambiar variables/credenciales ni repetir migraciones o eliminar fixtures. Las prohibiciones de commit/push de la preparación siguiente quedan superadas por esta autorización.

## Preparación final para publicación — completada, sin publicar

- Solicitud vigente: auditoría final, identificar nueve equipos/ocho fotos y preparar retiro sin eliminar, verificar catálogo libre de empresas, preparar revisión de 46 registros y plan exacto Render. Prohibidos commit/push/despliegue, cambios de variables/credenciales y production; no más desarrollo innecesario de módulos, ni muebles/electrodomésticos.
- Auditoría 2026-11-17 18:19 UTC en RepeatableRead READ ONLY: branch br-flat-smoke-b4kdmosq, endpoint ep-raspy-dream-b476uukh, base neondb, VerifyFull. Inventory 4 / Auth 1 / DP 1 aplicadas; pending=[] y HasPendingModelChanges=false en los tres contextos. Filas anteriores de 36 tablas preservadas; Identity/llavero/historial sin cambios. 55 equipos/21 fotos; cero escrituras remotas. Comprobación adicional READ ONLY: tres triggers de asignaciones habilitados y cuatro índices únicos críticos válidos.
- Hallazgo importante: de 46 registros anteriores, 41 tienen códigos PRUEBA_/REG_SIMPLE_/VALIDA_ de fases previas. Los cinco restantes EQ_1, EQ_2, EQ_3, EQ_4, EQ-5 también requieren confirmación. No afirmar 46 activos empresariales ni ampliar purga. Los 46 siguen sin custodia y con conciliación pendiente.
- Hoja privada de 46 filas: C:\Users\jose1\AppData\Local\Temp\opencode\assignments-neon-validation\conciliacion-46-equipos.csv (UTF-8 BOM, separador punto y coma). IDs/códigos/nombres actuales y marca de pruebas anteriores; propietario/usuaria/área/custodio/confirmación física en blanco. No hay importador; registrar decisiones por UI auditada según CONCILIATION_GUIDE.md.
- TEST_DATA_RETIREMENT.md lista nueve IDs y ocho PhotoEvidenceId exactos. Cloudinary verificó ocho image/authenticated con versión/AssetFolder correctos. Manifiesto privado release-fixture-manifest.json con public_id/version/hash; release-related.private.json con FKs/IDs. 146 filas objetivo = nueve equipos + 137 relaciones, incluidas 20 operaciones de equipo/seis custodias. Otras diez operaciones de catálogo no incluidas. Inmutabilidad impide purga ordinaria; no se incluyó SQL destructivo ejecutable. Requiere respaldo actual de 36 tablas + bytes de ocho fotos, ensayo y excepción autorizada de dos triggers exactos. No borrar por prefijo/carpeta ni asumir transacción Cloud/DB; después de destroy puede cambiar versión al restaurar.
- CPRSA/DMA/MAA admitidas por nombre libre en interfaz existente (160 caracteres, duplicado normalizado); razón social/fiscal opcionales. Verificados código/formulario y evidencia web previa; no se guardaron nombres reales. Conciliación existente por Classify + ReconcileAssigned/ReconcileFree, sin inventar responsable ni fecha original; solo Libre/Ocupado.
- C activo local RSA3072 válido hasta 2028-11-13 16:16:56 UTC; A/B hasta 2027-11-12 y necesarios para dos claves antiguas. No generar otro certificado por rutina. Sin secretos de bootstrap/reset locales. Credencial PG expuesta sin rotación acreditada sigue pendiente; antiguo password Identity sí se reseteó según SECURITY.md; Cloudinary requiere confirmar inventario/exposición. Ningún secreto/variable cambiado.
- Publish Release aislado correcto con boot Blazor y bibliotecas Skia Linux presentes; no certificados/archivos privados/configuración Development publicados. Suite segura 54/0/35 omitidas (opt-ins deshabilitados), sin fixtures nuevos; conservar 89/0/0 de validación previa. Auditoría NuGet con transitivos: sin vulnerabilidades conocidas en ambos proyectos. Docker no instalado: build/ejecución Linux pendientes. GET Render público healthz204/acceso200/boot200; no prueba deployment/variables/endpoint efectivo ni sesión autenticada.
- Informe principal RELEASE_READINESS.md en raíz del repositorio; DEPLOYMENT.md con pasos del servicio actual, variables exactas C+A/B, destinos Database/DP, auto-deploy antes de un futuro push autorizado, roles/rotaciones, smoke y rollback de imagen conservando esquema/llavero/credenciales seguras. Dashboard exige intervención del usuario; sin sesión/API autorizada del agente. No Down ni restauración de baseline antiguo sobre escrituras nuevas. RENDER_STARTUP_FIX/RENDER_STAGE_A marcados históricos, no órdenes vigentes de importar/disco.

## Trabajo actual: empresas y asignaciones validadas en Neon, NO publicadas

- Usuario aprobó Build y luego migración/validación real exclusivamente en test-migracion-inicial, después de comprobar rama, integridad y recuperación. Siguen sin autorizarse commit/push/despliegue, otra rama o conciliación de activos anteriores. No pedir contraseñas. El último HEAD publicado sigue siendo 8703f93; el código del módulo permanece en worktree.
- Validación 2026-11-17 completada: SQL revisado y única pendiente 20261116181150_CompaniesAndEquipmentCustodies; branch remoto br-flat-smoke-b4kdmosq y endpoint ep-raspy-dream-b476uukh, VerifyFull. Respaldo de 33 tablas/399 filas/3 secuencias restaurado en base local aleatoria y comparado antes de migrar. Migración en tx aplicada; timeout externo después del commit se aclaró con postflight independiente, sin repetirla. Ninguna migración pendiente; tres triggers y backfill correctos. Detalle ASSIGNMENTS_NEON_VALIDATION.md.
- Suite final Release con todos los opt-ins autorizados: 89 aprobadas/0 fallidas/0 omitidas; 23 checks de servicio Neon y 78 viewport/estado (13x6) con HTTPS local + Neon/Cloudinary reales. Axe0/overflow0/pageErrors0; teclado, Escape anidado, contain, Consulta sin escritura, foto anónima302, tacto sintetizado aprobados. Detector Impeccable []. No cámara física/Safari ni despliegue Render.
- Auditoría final: filas originales de las 36 tablas postmigración conservadas; Identity/security/historial sin cambios. Equipos46→55, fotos13→21: nueve equipos ficticios nuevos (7 definitivos/2 borradores), ocho fotos reales, dos empresas ficticias, seis custodias/30 operaciones. Prefijo principal VALIDA_ASIG_DFB5860FEE: laptop c0cb6690-56c7-4e8a-988c-09c302d5b4c8 ocupada; monitor a82aa720-4190-455b-aebb-09716134bd08 libre No operativo; borrador69c00dd2-4255-4452-a370-9144d486a72a. Conservar intentos fallidos/fixtures; no limpiar datos o fotos sin autorización.
- Tests persistentes antiguos adaptados a foto real y edición con storage configurado mediante RemotePhotoFixture; guardas host/TLS/branch/endpoint y códigos ficticios. Primer intento10/2, repetición2/0 y suite completa89/0/0. Seis fotos históricas/nuevas leídas con hash correcto; dos claves y dos cargas históricas DP descifradas con C+A/B y generación automática deshabilitada, sin modificar llavero.
- Evidencia/backup privados fuera de repo en C:\Users\jose1\AppData\Local\Temp\opencode\assignments-neon-validation; capturas ignoradas .impeccable/review/assignments-neon-*. No imprimir cookies, backup de Identity ni certificados. El ensayo acredita recuperación lógica, no PITR de Neon. Catálogos legales y revisión de46registros anteriores pendientes;41 tienen marcadores de pruebas previas, según auditoría posterior.
- Nuevas entidades Company, EquipmentCustody, EquipmentOperation; reutiliza Equipment/StaffMember/Area/Department/Site/Location. Tres tablas nuevas companies/equipment_custodies/equipment_operations; no tablas duplicadas de empleados/Identity. Actor auditado se obtiene de Identity, no de trabajador ni DTO cliente.
- Disponibilidad SOLO Libre/Ocupado derivada de custodia principal activa; no columna ni selector manual. SharedOffice es modalidad, no disponibilidad adicional. Condición técnica/conciliación separadas. Stats definitivos según ámbito empresarial/filtros, antes de paginar; RepeatableRead mantiene suma libre+ocupado=total. Filtro de disponibilidad se aplica a filas después del desglose.
- OwnerCompanyId, UsingCompanyId, OwnerAreaId son nullable e independientes. Clasificar no altera custodia/ubicación y no presupone transferencia legal. Ningún seed CPRSA/DMA/MAA: nombres legales deben confirmarse antes de cargar catálogos reales. No inferir empresa de ubicación/área/usuario.
- Migración aplicada 20261116181150_CompaniesAndEquipmentCustodies solo a la rama autorizada; script CompaniesAndEquipmentCustodies.review.sql. Legacy queda sin empresa/área, NeedsCustodyReconciliation=true. Altas nuevas false. Verificadores anteriores activos pero CanReceiveEquipment=false; deben revisarse antes de recibir equipos. Solo backfill de perfil Computer para las categorías informáticas conocidas; no cambia técnica/fotos/códigos.
- Asignar/transferir/devolver/conciliar: transacción, equipo FOR UPDATE, OperationsRevision y custodia esperada, RequestId con hash/actor idempotente. Transferencia revierte íntegra si falla auditoría. Índice activo único, FKs restrictivas/compuestas y triggers de historia/inserción. Worker/empresa/área snapshots preservados; cambios posteriores no reescriben movimientos.
- UI conserva inventario/registro rápido/completo, foto obligatoria y ventana amplia, sin lateral permanente. Tres tarjetas y tabla de nueve columnas, filtros empresa propietaria/usuaria, área/responsable/disponibilidad, libres+funcionales; sección Asignaciones en expediente y /asignaciones para operar. Catálogos en vista del módulo con empresas/personal/áreas/departamentos/sedes/ubicaciones.
- Inactivar trabajador no libera automáticamente: sigue responsable hasta devolución/transferencia; puede devolverse custodia de inactivo. Libre/funcional usa última inspección explícita y ausencia de custodia. **Regla actualizada por asignaciones contextuales:** inspección opcional; solo si se registra exige persona y físico/operativo observados, sin copiar condiciones. Organización opcional. Las pruebas históricas79/0/10 de abajo verificaban la antigua exigencia y se conservan como historia, no regla vigente. Fechas UTC/conciliación original desconocida conservadas.
- Arquitectura futura: TechnicalProfile Computer/General en categoría, custodia independiente de tipo del activo. No se refactorizó RAM/procesador/discos ni se implementaron formularios de muebles/electrodomésticos. Categorías del registro actual permanecen las admitidas previamente; no afirmar editor dinámico completo.
- Pruebas locales finales Release: suite 79 aprobadas/0 fallidas/10 omitidas de 89, con 14 casos nuevos de AssignmentTests y regresiones fotos/DP. Incluye script idempotente real repetido dos veces en base local, rechazo sin condiciones/inspector y devolución averiada conservando entrega original. Variable INVENTARIOCPR_ASSIGNMENTS_LOCAL_POSTGRES acepta solo loopback postgres; crea/elimina bases aleatorias inventariocpr_custody_test_GUID. No carga secretos ni toca Neon. Se corrigió solo el helper de BlazorRestoreTests para encontrar fuentes al usar artifacts externos; su comprobación Docker no se omitió.
- Navegador local Kestrel HTTPS+Identity ficticio+PostgreSQL loopback: 66 combinaciones (11 estados ×6 tamaños), Axe0/overflow0/errores0; asignar/transferir compartido/devolver con condiciones explícitas/catálogo/filtros/conteos/borradores excluidos y teclado/tacto sintetizado aprobados. Imágenes simuladas localmente, no nuevos recursos Cloudinary. Evidencia ignorada .impeccable/review/assignments-*. Selección visual inicialmente falló por aria-pressed mayúsculo; se corrigió con tokens lowercase y recapturó todo. Reviewer calificó fix resuelto/ship y revisó delta de inspector/condiciones/borradores sin defectos materiales; documentador verificó continuidad CPR sin tokens nuevos. Detector final [], build/publish Release con boot Blazor correctos. Fuente final: ASSIGNMENTS.md; no confundir con validación externa/publicación.

## UI actual: detalle amplio y fotografía completa, publicación autorizada

- Usuario pidió abrir foto principal con clic y rediseñar detalle; eligió expresamente Ventana amplia mediante pregunta estructurada. Implementado localmente: diálogo nativo centrado hasta 70rem, foto/identidad en dos columnas y móvil a pantalla completa; cabecera y pie persistentes, secciones y botón Fotografías.
- EquipmentPhotoViewer nuevo abre imagen privada completa sin recorte (contain), con carga/error/reintento, Escape independiente y retorno de foco/scroll. Gallery original conservada; editar/cancelar mantiene la ficha. Se usa ID factual del equipo para restaurar foco incluso tras refrescar filas o pasar a tarjetas móviles.
- Validación final: 19 capturas/checks (ocho tamaños overview/visor + vacío/vertical/error), Axe 0, sin errores de página ni peticiones de mutación; tacto sintetizado aprobado, foco tras refresh/resize aprobado, suite 54 aprobadas/21 omitidas/0 fallidas. Revisor independiente disposition ship, sin correcciones materiales; documentador verificó compatibilidad con sistema existente y se actualizó solo prosa Layout de DESIGN.md. Detector final []. No tokens, datos, permisos, migraciones o Data Protection modificados.
- Fuente vigente: DETAIL_VIEW_VALIDATION.md y .impeccable/surfaces/inventory-equipment-detail.md. Los archivos de captura son ignorados .impeccable/review/detail-wide-*; no hay rasters nuevos que se publiquen en el producto. El usuario autorizó commit/push al solicitar «publicalos». Verificar la nueva versión en Render tras subirla, sin nuevas migraciones ni configuración Data Protection.
- Render ya sirve la versión de registro nueva (healthz 204, confirmDiscard(message) presente), por lo que el bloqueo de configuración de la sección histórica siguiente está resuelto. El marcador de detalle amplio (panel.showModal()) aún no aparece públicamente: este cambio visual es local. No repetir importación de secretos ni generar certificados para esta mejora de UI.

## Historial: bloqueo inicial de publicación y corrección preparada

- El usuario autorizó commit/push/despliegue. Publicación inicial 6705a08 en main confirmada en origin. Render falló: InvalidOperationException por faltar DataProtection:UseDatabase=true/certificado, y continúa mostrando los assets anteriores. No afirmar que la nueva versión está Live ni que la foto ya es obligatoria en esa pantalla antigua.
- El usuario está dentro del dashboard en su navegador normal; el acceso Google desde Chrome automatizado fue rechazado. No intentar evadir ese control, extraer cookies personales ni solicitar contraseñas por chat.
- Se preparó un certificado definitivo RSA3072 exclusivo Render-KeyProtection, vence 2028-11-13; no es certificado de tests ni HTTPS. Respaldo User Secrets InventarioCPR-local: RenderDeployment:DataProtection:Certificate:Base64 y Password. No imprimir valores. Certificados históricos A/B permanecen como lectores y las dos claves Neon se descifran correctamente; no se escribieron ni retiraron claves remotas.
- Archivo seguro externo a Git con siete variables: C:\Users\jose1\AppData\Local\Temp\opencode\render-config\InventarioCPR.Render.env. ACL usuario local. Usuario debe importarlo desde Render → Environment → Add from .env → Save, rebuild, and deploy. No contiene ni cambia contraseñas PostgreSQL/Cloudinary. No retirar el guard de configuración de producción para eludir el fallo.
- Validación de configuración/certificado: roundtrip local entre proveedores y lectura histórica Neon aprobados. Render aún no configurado desde esta sesión. Runbook sin secretos en ../RENDER_STARTUP_FIX.md.
- Revisión de solo lectura detectó un Draft sin DraftPayload creado por el runtime antiguo, sin historia técnica. Se corrigió la recuperación para hidratar categoría/serie/técnica/inspector desde los datos originales y preservar revisión técnica al finalizar. Prueba con datos ficticios en PostgreSQL local: diez casos de registro obligatorio aprobados, cero fallidos. Ninguna modificación de ese borrador real y ninguna migración adicional.

## Prioridad actual: fotografía obligatoria validada con Neon y Cloudinary reales

- Última autorización: aplicar `20261112200209_EquipmentDraftFinalization` solo a test-migracion-inicial y ejecutar pruebas ficticias reales. Sin commit/push/despliegue, sin cambiar credenciales ni Data Protection.
- Antes de escribir, PostgreSQL devolvió branch_id br-flat-smoke-b4kdmosq y endpoint_id ep-raspy-dream-b476uukh. Host aprobado con pooler, TLS VerifyFull y comparación con ExpectedHost/NeonMigrationTest/NeonDevelopmentApp distinta de NeonDirect. Solo la migración autorizada estaba pendiente; SQL idéntico al generado y permisos verificados.
- Aplicada una vez, defaults nuevos Draft/true y dos checks/índices verificados. Los 42 equipos anteriores quedaron Definitive/false; comparación inmediata conserva todas las columnas originales y otras tablas. No hay autorización para otra rama ni para publicar.
- Tres fixtures finales conservados: VALIDA_OBL_CONC_1778092C56 (8bf0f83c-844a-4de4-8689-f378bc2c9b71), VALIDA_OBL_RAPIDO_1778092C56 (03940b48-052d-46bb-9927-5f1cc90f8520), VALIDA_OBL_COMPLETO_1778092C56 (38f174e5-82df-4658-854d-1e8c5b79a583). Son tres equipos, cuatro fotos, cuatro reservas completadas, cuatro periodos de principal y ningún borrador de estos fixtures pendiente. Carpeta real exclusiva: inventariocpr-pruebas/foto-obligatoria-20261112. No eliminar evidencias.
- Navegador: guardó borrador sin foto, cerró Chrome realmente y lo recuperó en otro proceso; subida real/retry/principal/finalización/listado definitivo/ausencia de Borradores/recarga aprobados. Completo conserva CPU ficticia, RAM manual 16 GB y SO ficticio.
- Fallos: cliente temporal con key deliberadamente inválida rechazado por Cloudinary real (sin cambiar credenciales habituales), recuperación misma reserva/PublicId y misma evidencia al repetir. En UI, primer POST abortado por Playwright y recuperado; no fue caída espontánea remota. Dos finalizaciones Task.WhenAll reales contra Neon dejaron un equipo/una evidencia/un único hecho.
- Seguridad: finalizar sin foto y SaveAsync sobre Draft rechazados; código repetido no crea otro equipo. CSRF ausente 400, foto ajena principal/lectura 404, bytes inválidos 400, ruta alternativa finalize 405; anónimo/cookie manipulada 302, sesión Consulta controlada lee 200 pero escritura con token válido 302 a acceso denegado. No se cambiaron roles de la cuenta.
- Harness HTTPS local usa componentes y servicios de producción, Neon/Cloudinary reales y cookie emitida controladamente con la cuenta existente (solo lecturas Identity, sin contraseña real ni logout que cambie stamp). Su protección de cookies es efímera solo en el host de validación; no modifica el llavero/configuración de la app. No equivale a ejecutar Program.cs/Render completo.
- Auditoría final: todas las filas originales de 33 tablas siguen idénticas; Identity y Data Protection también sin nuevas filas ni cambios de conteo. Adiciones únicamente de fixtures: equipment +3, categoría +1, nota +1, fotos +4, reservas +4, periodos +4, técnica +1. La antigua discrepancia de access_users sigue sin causa determinada, sin cambio nuevo observado.
- Impeccable realmente cargado: 36 combinaciones de flujo y seis de galería = 42; Axe 0, overflow 0, footer visible, teclado y viewport 390x430. Touch sintetizado Chromium abre tarjeta/visor/cierra; input capture=environment probado con fichero y Source Camara confirmado en Neon. No cámara física/Safari. Detector [] y publish Release con boot Blazor correcto.
- No hubo modificaciones de código funcional en esta fase; se validó la implementación existente. Informe vigente: MANDATORY_PHOTO_REAL_VALIDATION.md. Reportes privados/fixtures en C:\Users\jose1\AppData\Local\Temp\opencode\mandatory-photo-real y capturas ignoradas .impeccable/review/mandatory-real-*; no versionar cookies/snapshots privados.
- Pendiente: autorización de publicación y validación completa de esa versión en Render, login manual con contraseña real y dispositivos físicos. No volver a planificar Data Protection como objetivo de esta tarea ni solicitar certificados ahora.

## Historial: implementación local anterior a la autorización de migración

- El usuario pidió implementar el flujo, preparar migración y presentar esquema **sin aplicarlo a Neon**, sin commit/push/despliegue, sin certificados definitivos y sin alterar Data Protection ya validado.
- Nuevos registros: Borrador → Definitiva. SaveDraftAsync conserva ID estable y JSON parcial acotado a 64 KiB; revisión optimista e idempotencia. Borradores excluidos por defecto de ListAsync/count y filtros de condición; vista Borradores permite retomarlos.
- FinalizeRegistrationAsync valida mínimos y datos opcionales, revisa versión, bloquea la fila igual que las fotos, exige principal del mismo equipo con upload completado y verifica objeto privado/hash antes del commit. No aceptar una foto seleccionada o reserva como confirmación. Repetir la finalización no duplica hechos.
- Primera subida confirmada elige principal automáticamente si no hay otra; varias fotos y reintentos conservan reservas y evidencias. No hay borrado de fotos. No retirar RequiresRegistrationPhoto ni devolver Definitive a Draft.
- Migración preparada: 20261112200209_EquipmentDraftFinalization. Seis columnas nuevas en equipment: RegistrationState, RequiresRegistrationPhoto, DraftPayload, RegistrationRevision, RegistrationUpdatedAtUtc, FinalizedAtUtc; índice por estado/código y dos checks. Backfill legacy con Definitive/false y fechas nulas, luego defaults Draft/true para altas nuevas. Down se rechaza si ya hay nuevos equipos/borradores. No toca tablas Identity, fotos ni security.
- El formulario rápido/completo existente tiene Guardar borrador, galería, principal confirmada y Finalizar registro; deshabilita finalizar si hay cambios/archivos pendientes. Fotos múltiples, previews, progreso, cámara compatible y retry reutilizados. Se corrigió carrera JS al cerrar/reabrir galería y se reforzó foco dentro del modal.
- PostgreSQL local desechable disponible en 127.0.0.1:55439: binarios npm @embedded-postgres/windows-x64 instalados solo en temporal. Pruebas de este flujo crean/borran bases aleatorias inventariocpr_registration_test_<GUID>. Nunca usar los opt-ins antiguos de Neon para intentar validar el modelo nuevo antes de autorizar migración.
- Harness UI temporal draft-ui: solo base local, Identity ficticio local y Cloudinary simulado en memoria. No es un despliegue ni prueba nueva de Cloudinary real. Capturas/evidencias ignoradas en .impeccable/review/mandatory-*.
- Revisión de checksum Neon solo lectura: 31/31 tablas public coinciden con baseline posterior a Data Protection; una cuenta Identity y dos claves DP. No se vio cambio nuevo. La discrepancia inicial de access_users sigue sin poder atribuirse retroactivamente; no afirmar que su causa está resuelta.
- Fuente del esquema, pruebas finales y pendientes: MANDATORY_PHOTO_REGISTRATION.md. Reglas RN-111/116 actualizadas y RN-117 aprobada. La propuesta EquipmentDraftFinalRegistration.md ya remite a la implementación; no confundirla con funcionalidad pendiente de programar.
- Resultados finales: 64 pruebas aprobadas, 0 fallidas y 10 omitidas (74 total); los nueve casos de MandatoryPhotoRegistrationTests pasaron con PostgreSQL local. Chromium: 36 combinaciones de viewport/estado, Axe 0, overflow 0, sin errores de página; foco/teclado, targets y viewport 390x430 verificados. Detector Impeccable final []; publish Release con boot Blazor y EF sin cambios pendientes. No son pruebas de Cloudinary real ni cámara física.

## Actualización prioritaria: Data Protection real en Neon

- Última autorización: aplicar y validar `20261112184907_PersistProtectionKeys` **solo** en `test-migracion-inicial`; sin commit, push, despliegue, cambios de credenciales ni escritura en inventario/fotos/Identity.
- Se verificó directamente con PostgreSQL `neon.branch_id=br-flat-smoke-b4kdmosq` y `neon.endpoint_id=ep-raspy-dream-b476uukh`; host `ep-raspy-dream-b476uukh-pooler.c-6.us-east-2.aws.neon.tech`, TLS VerifyFull. Coincide con conexiones aprobadas y difiere de NeonDirect; no se conectó a ese destino.
- Migración aplicada: esquema security, tabla data_protection_keys y __DataProtectionMigrationsHistory independientes. Postflight: dos claves cifradas, una entrada de migración, dos tablas. No borrar claves históricas ni volver a migrar otra rama.
- Seis fases reales pasaron en procesos separados: creación/recuperación, cookie tras reinicio, antiforgery, rotación A→B y lectura histórica, arranque rechazado sin A y configuraciones inseguras rechazadas. EF/Npgsql y startup check de producción; transporte HTTP local TestServer, no Render.
- Identity Neon se usó solo para leer cuenta y emitir/validar cookie controladamente; no se verificó contraseña real ni se ejecutó /salir contra Neon porque modifica stamp. Password-login/logout completo se verificaron en SQLite local con llavero Neon; el signout de cookie Neon no escribió la cuenta.
- Auditoría: comparación inicial de la migración difirió en access_users (30/31 tablas coincidentes), causa no determinada. No afirmar invariancia total en ese intervalo. Nueva línea base posterior a migración: 31/31 tablas public idénticas tras todas las pruebas. No restaurar datos para ocultar la diferencia.
- Certificados de prueba A/B RSA3072 preservados en User Secrets InventarioCPR-local: DataProtectionValidation:Neon:CertificateA:Base64, CertificateB:Base64 y CertificatePassword. No imprimir valores ni activar esos certificados como solución definitiva. Respaldo comprobado; configuración activa habitual no cambió.
- Para Render usando este llavero: certificado activo definitivo C + A/B solo de lectura histórica; sin ellos falla startup. C no recifra automáticamente las claves existentes; generación de nueva clave con C y/o recifrado es parte de la activación pendiente autorizada. Resolver transición del antiguo llavero de disco y credenciales expuestas antes de publicación. No se configuró ni reinició Render.
- Fuente actual: DATA_PROTECTION_NEON_VALIDATION.md, DATA_PROTECTION.md, SECURITY.md, INTEGRATIONS.md y ../DEPLOYMENT.md. Las afirmaciones antiguas de «Render no desplegado» o «Identity deshabilitada» de secciones históricas no describen el servicio ya publicado; esta versión Data Protection aún no está publicada.
- Harness privado temporal: C:\Users\jose1\AppData\Local\Temp\opencode\dp-neon-validation; resultados sin secretos en *.result.json, secretos/cookies fuera de Git. No ejecutar phase1 de nuevo con solo A después de la rotación: el llavero ahora necesita A y B.

## 1. Identidad del proyecto

- **Nombre:** InventarioCPR
- **Empresa:** Consorcio Publicitario
- **Tipo:** Sistema web interno
- **Objetivo:** Controlar los activos tecnológicos, sus responsables, condiciones, mantenimientos y costos durante toda su vida útil.

## 2. Stack tecnológico confirmado

- Framework: Blazor Web App
- Lenguaje: C#
- Backend: ASP.NET Core integrado
- Interactividad: Interactive Server
- Base de datos: PostgreSQL en Neon (`neondb`); migración aplicada solo en `test-migracion-inicial`, no en `production`.
- ORM: Entity Framework Core 10 / Npgsql 10 (primera migración local preparada y probada en rama aislada)
- IDE principal: JetBrains Rider
- Agente de programación: OpenCode
- Terminal: Warp
- Arquitectura: monolito modular

No cambiar las tecnologías seleccionadas sin autorización.

Verificar las versiones instaladas antes de agregar dependencias.

## 3. Estado actual del proyecto

### Confirmado
- Proyecto Blazor creado mediante Visual Studio.
- OpenCode funcionando desde Warp.
- Archivo AGENTS.md creado y reconocido por OpenCode.
- Requisitos generales del sistema definidos.
- Proyecto configurado para .NET 10 (`net10.0`).
- Sistema visual CPR, layout responsive y paginas Inicio e Inventario implementados.
- Componentes compartidos de botones, tarjetas, iconos y estados implementados.
- Se confirmó la necesidad de características técnicas estructuradas por categoría y de conservar su configuración histórica.
- Se verificaron Neon y Cloudinary. En la rama aislada `test-migracion-inicial`, `neondb` contiene las 20 tablas del inventario, las 7 tablas de Identity y sus historiales EF separados; `production` no se modificó.
- Modelo de inventario inicial y migración `InitialInventorySchema` generados localmente y probados en la rama Neon `test-migracion-inicial`; no aplicados a `production`.
- `AddIdentityAccess` aplicada exclusivamente a la rama aislada tras autorización expresa; ninguna cuenta ni rol creado todavía. Identity permanece deshabilitado en la aplicación.
- Identity habilitado por defecto y perfiles habituales de Rider (`http`, nombre heredado, y `https`) conectados a `https://localhost:7228` con certificado de desarrollo confiado; `https-identity-local` se conserva. El modo anónimo exige `anonymous-tests-local` explícito en loopback.
- El primer bootstrap autorizado creó únicamente una cuenta administradora ficticia y tres roles provisionales en `test-migracion-inicial`. El procedimiento temporal ya no forma parte del código; el usuario debe retirar los tres secretos `Security:Bootstrap:*` localmente.

### Por verificar
- Estado de la skill blazor-architecture.
- Revisión empresarial y autorización antes de aplicar la migración a la rama principal.
- Páginas y funcionalidades existentes.

### Pendiente
- Aprobación de las decisiones empresariales pendientes antes de habilitar los flujos funcionales.
- Implementación de módulos.
- Operaciones de imágenes autorizadas y persistencia real de evidencias.
- Activación y prueba real del sistema de permisos, cuentas ficticias y sesiones después de autorización separada para bootstrap.
- Reportes.

## 4. Requisitos del inventario

El inventario debe permitir registrar:

- Computadoras de escritorio.
- Laptops.
- Monitores.
- Teclados y mouse.
- Discos externos.
- Cámaras.
- Equipos de grabación.
- Otros dispositivos tecnológicos.

Cada equipo debe contar con:
- Código único.
- Información técnica.
- Fotografía principal.
- Galería fotográfica.
- Ubicación actual.
- Estado físico.
- Estado operativo.
- Historial de responsables.
- Historial de movimientos.
- Historial de mantenimientos.
- Historial de gastos.

Para el alta inicial solo son obligatorios código único, categoría y nombre descriptivo. Los demás datos pueden completarse progresivamente sin inventar valores. Los códigos heredados del Excel, como `EQ_1`, se conservan.

## 5. Historial de usuarios

El sistema debe permitir responder:

- ¿Quién tiene actualmente el equipo?
- ¿Quiénes lo utilizaron anteriormente?
- ¿Cuándo recibió cada usuario el equipo?
- ¿Cuándo lo devolvió?
- ¿En qué condiciones fue entregado?
- ¿En qué condiciones fue devuelto?

Nunca reemplazar el historial anterior al realizar una nueva asignación.

## 6. Mantenimientos y gastos

Registrar:
- Mantenimientos preventivos.
- Reparaciones correctivas.
- Fallas detectadas.
- Diagnósticos.
- Servicios técnicos.
- Repuestos comprados.
- Cantidad y costo de repuestos.
- Costos de mano de obra.
- Fotografías y comprobantes.

Permitir calcular el gasto histórico total de cada equipo sin duplicar importes.

## 7. Control fotográfico

Las fotografías deben permitir identificar el equipo y documentar su condición.

Conservar:
- Fotografías iniciales.
- Fotografías de entrega.
- Fotografías de devolución.
- Evidencias de daños.
- Fotografías de reparaciones.
- Fotografías del estado actual.

Nunca sobrescribir evidencias históricas.

## 8. Salidas y retornos

Controlar temporalmente equipos utilizados fuera de la oficina.

Registrar:
- Equipos retirados.
- Persona responsable.
- Fecha y hora de salida.
- Destino o motivo.
- Fecha y hora de retorno.
- Estado al devolver.
- Observaciones y evidencias.

## 9. Módulos previstos

1. Dashboard.
2. Inventario.
3. Asignaciones y devoluciones.
4. Mantenimientos.
5. Gastos y repuestos.
6. Personal y áreas.
7. Reportes.

Control de salidas y retornos como funcionalidad de movimientos.

## 10. Decisiones técnicas

### DEC-001
Usar Blazor Web App en lugar de separar frontend y backend.

Estado: Confirmada.

### DEC-002
Utilizar PostgreSQL como base de datos.

Estado: Decidida, implementación pendiente de verificar.

### DEC-003
Cada equipo tendrá un expediente digital permanente.

Estado: Confirmada.

### DEC-004
Conservar historial de asignaciones, mantenimientos y fotografías.

Estado: Confirmada.

### DEC-005
Desarrollar los módulos progresivamente, comenzando por el modelo de datos y el inventario.

Estado: Planificada.

### DEC-006
BUSINESS_RULES.md es la referencia base para diseñar entidades, servicios, persistencia y operaciones.

Las reglas fundamentales confirmadas incluyen código único, expediente permanente, historial de asignaciones, una sola custodia vigente, entregas y devoluciones, mantenimientos, gastos, fotografías, movimientos y validación crítica en servidor.

Estado: Confirmada.

### DEC-007
Los mantenimientos pueden registrarse sin gastos asociados. La validez técnica del mantenimiento no depende de que existan repuestos o costos.

Estado: Confirmada.

### DEC-008
La auditoría debe priorizar operaciones críticas y debe existir control de concurrencia en asignaciones, devoluciones y movimientos.

Estado: Confirmada.

### DEC-009
Baja y reactivación no tendrán doble aprobación obligatoria en todos los casos. La autorización se basará en permisos y podrá incorporar aprobación adicional configurable.

Estado: Confirmada.

### DEC-010
El equipo conserva su identidad general y registra características técnicas según categoría. Computadoras y laptops requieren estructura para procesador (fabricante, modelo y denominación), RAM total y módulos conocidos, múltiples unidades SSD/HDD/NVMe con capacidad, sistema operativo cuando aplique y observaciones. Otras categorías admiten atributos específicos tipados. Los datos desconocidos se pueden completar después.

Ampliaciones y reemplazos conservan configuración anterior y nueva, y se relacionan con mantenimiento y gastos reales cuando correspondan. El formulario de registro debe adaptar sus secciones a la categoría; las validaciones finales serán del servidor.

Estado: Confirmada como requisito; entidades y persistencia pendientes.

### DEC-011
Se admiten expedientes inicialmente incompletos con solo código único, categoría y nombre descriptivo obligatorios. Los datos opcionales distinguen no registrado, no aplicable y pendiente de verificar; el expediente mostrará los pendientes explícitos. Responsable vigente, ubicación física, condición física y condición operativa son dimensiones independientes.

La última verificación debe registrar fecha real y persona que verificó, manteniendo revisiones anteriores. Las observaciones originales, fotografías y cambios técnicos se preservan históricamente. Los códigos existentes del Excel se conservan sin convertirlos automáticamente al formato de código futuro propuesto.

Estado: Confirmada como requisito; operaciones y persistencia pendientes.

## 11. Registro de progreso

### 2026-10-26
- Se confirmó la creación del proyecto Blazor.
- Se confirmó el uso de Warp + OpenCode.
- Se seleccionó Rider como IDE recomendado.
- Se creó y verificó AGENTS.md.
- Se preparó la estructura inicial de memoria.
- Se revisó y aceptó BUSINESS_RULES.md como base, manteniendo separadas las reglas confirmadas de las propuestas pendientes.
- Se confirmó que los mantenimientos pueden existir sin gastos, que la auditoría se concentra en operaciones críticas y que baja/reactivación usarán permisos configurables.
- Se implementó la fase visual inicial con sistema CSS CPR, layout responsive, sidebar, topbar, menú móvil accesible y componentes Razor compartidos.
- Se reemplazaron las páginas de muestra por Inicio e Inventario; las operaciones dependientes de datos permanecen explícitamente deshabilitadas y no se añadieron datos simulados.
- Se verificaron las rutas `/` e `/inventario`, la compilación sin errores ni advertencias y la composición a 1440 px, 1024 px y 390 px.
- Se documentó el contexto del producto en `PRODUCT.md` y el sistema visual implementado en `DESIGN.md` y `.impeccable/design.json`.
- Se amplió BUSINESS_RULES.md con las reglas RN-100 a RN-109 de características técnicas y se añadió una vista previa de ficha técnica por categoría sin persistencia.
- Se confirmaron los mínimos de alta y la clasificación de datos faltantes; se amplió la vista previa existente con identificación, custodia/ubicación/condiciones separadas, verificación y pendientes, sin importación ni guardado.
- Se verificó la compilación de estos cambios en una salida temporal aislada: cero errores y cero advertencias; la salida estándar de Rider estaba bloqueada por la aplicación en ejecución.

No se han implementado persistencia, autenticación ni operaciones funcionales de inventario.

### 2026-10-27
- Se añadió infraestructura separada para EF Core 10/Npgsql 10 y SDK CloudinaryDotNet 1.28.0; conexión directa Neon forzada a TLS `VerifyFull`, secretos locales mediante `UserSecretsId` y modelo provisional de equipo y metadatos de evidencia. Sin migraciones, cambios de tablas ni escrituras.
- Se añadió almacenamiento de fotografía autenticado, validación de JPEG/PNG (extensión, contenido, tamaño y dimensiones), recodificación sin metadatos y contrato de aplicación; no hay ruta de subida o descarga habilitada. El decodificador se cambió de ImageSharp a SkiaSharp (MIT): ImageSharp 3.2.0 era dependencia directa y bloqueaba Release sin licencia.
- `dotnet build` inicial comprobado: 0 errores, con advertencia de licencia ImageSharp. Posteriormente `dotnet build -c Release` comprobado tras el cambio: 0 errores, 0 advertencias. Dependencias restauradas sin advertencias de vulnerabilidad NuGet en esta configuración.
- `--check-connections` comprobado en Development: Neon y Cloudinary sin credenciales locales configuradas; no se pudo comprobar conectividad remota ni se llamó a Cloudinary. Ningún secreto se imprimió. Instrucciones locales en `INTEGRATIONS.md`.
- No hay autenticación ni autorización; antes de usar datos reales faltan identidad empresarial, permisos de acceso por evidencia/equipo, descarga autorizada y políticas de auditoría y antimalware.
- Se amplió `--check-connections`: consulta `SELECT 1`, TLS desde `pg_stat_ssl`, nombre de base y tablas desde metadatos; Cloudinary consulta autenticada de solo lectura (`GetUsageAsync`). Comprobación real ejecutada sin secretos locales: ambos servicios sin credenciales, por lo que nombre de base, tablas y autenticación remota siguen sin verificar. El usuario confirmó que aún no ha guardado los secretos. No se puede probar el comportamiento de entrega autenticada sin una evidencia de prueba.

### 2026-10-28
- Se corrigió el falso negativo TLS causado por `pg_stat_ssl` con el pooler: Npgsql impone `VerifyFull`. El diagnóstico en Development comprobó `SELECT 1` en `neondb`, ninguna tabla de usuario visible, ausencia de `public.__EFMigrationsHistory` y consulta autenticada de Cloudinary satisfactoria. Hubo un intento con timeout transitorio antes de una comprobación satisfactoria. El destino Development se eligió mediante `ASPNETCORE_ENVIRONMENT`; no se comprobó de forma independiente la etiqueta de entorno en la consola de Neon.
- Se sustituyó el modelo provisional por catálogos de categoría/marca/modelo, departamento/área, sede/ubicación y personal identificable; equipo con código heredado preservado y clave normalizada; revisiones técnicas completas con RAM, almacenamiento y atributos tipados por categoría; inspecciones, verificaciones, observaciones de ubicación, notas y marcadores explícitos de pendientes. `PhotoEvidence` conserva la relación con equipo y admite vinculación opcional a inspección del mismo equipo. No se añadieron asignaciones, devoluciones, mantenimientos ni flujos de fotos.
- Se generó localmente `20261028145612_InitialInventorySchema` y se inspeccionó el SQL `0 → InitialInventorySchema`: creación de 20 tablas de inventario y `__EFMigrationsHistory`, índices únicos/parciales, FK `RESTRICT`, restricciones de datos y sin inserciones empresariales. El script se generó en directorio temporal y **no fue ejecutado**; Neon permanece sin tablas creadas por este proyecto. `dotnet ef migrations has-pending-model-changes` informó que no hay diferencias entre modelo y snapshot. Falta validar ejecución real en PostgreSQL antes de aprobar despliegue.
- El código original `EQ_1` no se reformatea; solo se calcula su versión mayúscula/recortada para la unicidad. La fecha/hora se persiste como UTC (`timestamptz`, `DateTimeOffset` con offset cero); en la UI se convertirá a la zona configurable, con `America/La_Paz` pendiente de aprobación (DE-018). No se crean estados/categorías/atributos empresariales por defecto ni se importan los ~300 equipos de Excel.
- Pendientes de negocio: DE-001, DE-003, DE-018 y DE-021 a DE-028, entre otras decisiones de `BUSINESS_RULES.md`. Validaciones de futuras operaciones: coherencia de suma de módulos con RAM total, conversión/capacidad GB/TB, tipo de valor vs. definición del atributo, compatibilidad de categoría con ficha técnica, control de ediciones históricas/actor, procedencia y coherencia de marcadores, custodia y ubicación derivadas, concurrencia y auditoría. El esquema reserva estructuras, pero no implementa estos flujos ni afirma validarlos en BD.
- Revisión previa a prueba de migración en Neon: `InitialInventorySchema` mantiene índice único de `CodeNormalized` calculado sin alterar `Code`, único parcial para configuración vigente, FK compuesta de evidencia a inspección del mismo equipo y FK `RESTRICT`. El proyecto carece de `ConnectionStrings:NeonMigrationTest` en User Secrets (comprobado sin mostrar secretos); no se puede determinar el nombre de rama desde `neondb` ni desde `Development`. No se aplicó la migración ni se ejecutaron pruebas de escritura; esperar confirmación del hostname del endpoint de la rama `test-migracion-inicial`. Las instrucciones de configuración local están en `INTEGRATIONS.md`.
- Se añadió `InventarioCPR.Tests` a la solución con tres pruebas PostgreSQL parametrizadas: 20 tablas/historial/FK/índices, unicidad del código preservado con alta incompleta, y múltiples discos/versiones técnicas con rollback. El proyecto de pruebas compila; **no se ejecutaron las pruebas** porque no está confirmada/configurada la rama aislada. Exigen `NeonMigrationTest` y `NeonMigrationTest:ExpectedHost` distintos del endpoint por defecto; no usan EF InMemory. Antes de autorizar escritura, corroborar el endpoint y el ID de rama en la consola de Neon.
- Posteriormente se configuró `NeonMigrationTest` en User Secrets local con la cadena proporcionada por el usuario, manteniendo `NeonDirect` y Cloudinary. `--check-migration-test-connection` abrió el endpoint de prueba (distinto del predeterminado), TLS VerifyFull y `SELECT current_database()` devolvió `neondb`; **la pertenencia del endpoint a la rama `test-migracion-inicial` aún requiere cotejar el ID y el host en Neon**. No se aplicó la migración ni se ejecutaron pruebas de escritura.
- Una captura posterior de Neon mostró la rama `test-migracion-inicial`, base `neondb` y el endpoint directo que coincide con la conexión local. Se añadió `MigrationTestDbContextFactory`: EF CLI exige `-- --migration-test` y un host aprobado, y bloquea la coincidencia con `NeonDirect`; `dotnet ef dbcontext info` confirmó el endpoint de prueba. Antes de aplicar: 0 tablas de usuario en `public`, historial EF ausente y migración pendiente. Se ejecutó **solo** `dotnet ef database update InitialInventorySchema --context InventoryDbContext -- --migration-test` y EF informó `Done`.
- Después de aplicar: 20 tablas de inventario en `public`, historial EF existente y `dotnet ef migrations list` muestra `InitialInventorySchema` aplicada. Cuatro pruebas xUnit con PostgreSQL pasaron (0 fallos): tablas/historial/índices/FK sin cascada; alta parcial y unicidad de código normalizado; dos discos y revisión histórica con índice de vigente; rechazo de foto que referencia inspección de otro equipo. Los registros ficticios se crearon en transacciones revertidas; no hubo importación Excel ni subida a Cloudinary. `dotnet build InventarioCPR.slnx` sin errores ni advertencias. La rama `production` no fue objetivo de ninguna operación de escritura.
- El usuario aclaró que conservará `test-migracion-inicial` como rama aislada de pruebas y reservará `production` para el despliegue posterior; la captura reciente confirma el nombre de la rama. La captura del diálogo «Branch Expiration» muestra **«Expire branch on» desmarcado** y la fecha deshabilitada (no hay confirmación visual de haber pulsado «Confirm» después de la captura). Se añadió `ConnectionStrings:NeonDevelopmentApp` en User Secrets (host pooler del endpoint aislado), con guardas de destino frente a `NeonDirect`. `--check-development-app` verificó por lectura TLS, 20 tablas y la migración. EF informa sin cambios de modelo; no se generó otra migración.
- `InventoryService` usa transacciones de EF para altas/ediciones, catálogo elegido en formulario, códigos heredados, serie y datos técnicos opcionales, revisiones de RAM/discos, observaciones, ubicación/inspección separadas, verificación explícita «ahora» y marcadores. `/inventario` reutiliza `TechnicalFormPreview` con lista, detalle, edición y mensajes de validación; controles sin soporte de datos (responsable, compra, fotos, atributos especializados) quedan como vista previa. Se limita el host a loopback en Development y se impide arrancar la app en otros entornos mientras no exista autorización empresarial. Build de solución: 0 errores/advertencias; HTTP local `/inventario`: 200 y formulario renderizado. Detector Impeccable sin hallazgos.
- `InventoryService.CanWrite` exige `NeonDevelopmentApp:BranchConfirmed=test-migracion-inicial` en User Secrets; se configuró tras aclarar y comprobar el nombre/endpoint de esa rama. El botón de guardado y `SaveAsync` siguen limitados a `Development` local con el endpoint de la rama aislada, distinto de `NeonDirect`.
- Pruebas automatizadas ejecutadas en la rama aislada: **7 aprobadas, 0 fallidas**. La prueba de servicio dejó expedientes con código `PRUEBA_...` ficticios para consulta tras reiniciar; validó alta con solo mínimos, serie pendiente, duplicado normalizado rechazado, edición técnica con dos discos SSD/HDD, RAM y dos revisiones conservadas, ubicación/sede, inspección con persona, verificación ahora y observaciones. Una instancia nueva del servicio/contexto recuperó datos guardados; se detuvo y reinició la app dos veces, y `/inventario` respondió HTTP 200 mostrando el expediente ficticio en ambos arranques. Las otras pruebas de esquema/restricciones usan transacciones revertidas. No hubo escritos en `production` ni cambios a Cloudinary.
- Rediseño de `/inventario`: listado prioritario con buscador/filtros en PostgreSQL y paginación de 25, tabla de escritorio y tarjetas en móvil; expediente separado por secciones; un solo formulario existente ahora se abre con `<dialog>` nativo ancho máximo 1100px, pestañas de escritorio, pasos móviles, registro rápido, acciones persistentes, confirmación de descarte y restauración de foco. El servicio y el modelo EF se reutilizan; no se creó ni aplicó otra migración. Formato de RAM histórica `0.###` evita «16,000 GB»; pie lateral dejó de indicar falsamente «Sin conexión de datos».
- Verificación visual con Chrome/Playwright emulado en 360×800, 390×844, 768×1024, 1024×768 y 1440×900: capturas de listado/formulario/técnica en `C:\Users\jose1\AppData\Local\Temp\opencode\inventory-browser-check\captures\final-*.png`. Sin scroll horizontal en documento ni diálogo; scroll interno de contenido y controles táctiles ≥44px. En móvil se comprobó alta completa, registro rápido, edición técnica, conservación de campos entre pasos, listado/filtros, historial y foco/cierre con Escape y confirmación de descarte; teléfono horizontal 844×390 y viewport reducido 390×500 simulando teclado mantuvieron el campo enfocado por encima del pie. Axe WCAG A/AA: 0 violaciones en listado y tres secciones a 390px y 1440px; detector Impeccable: sin hallazgos. Se corrigieron un contraste transitorio del botón primario y atributos ARIA de pestañas. No se probó hardware real Android/iOS ni Safari: las capturas y gestos proceden de Chromium emulado.
- La salida estándar Debug quedó bloqueada por una instancia de Rider que no se cerró; `dotnet build InventarioCPR.slnx -p:UseAppHost=false -p:BaseOutputPath=...` en salida temporal y `dotnet test` correspondiente terminaron con 0 errores, 0 advertencias y 7 pruebas aprobadas. La instancia temporal usada para capturas se detuvo al terminar; la app de Rider no se modificó.
- Ajuste final de registro rápido: modal compacto de 480 px en escritorio y pantalla completa en móvil; capturas adicionales `quick-360x800.png` y `quick-1440x900.png` verificaron dimensiones y ausencia de pestañas. Build aislado final: 0 errores/advertencias; detector Impeccable: sin hallazgos.
- Alcance de acceso móvil: el navegador móvil emulado ejecutó registro y edición en la misma web; un teléfono físico en la red todavía no puede conectarse porque `Program.cs` escucha únicamente en `127.0.0.1` y no hay autenticación/autorización empresarial. Para recorrer oficinas con un teléfono real habrá que habilitar acceso autenticado y configurar un endpoint de red seguro antes de exponerlo; no se habilitó acceso público sin identidad.
- El filtro por condición además ofrece los valores efectivamente observados en las inspecciones vigentes (sin precargar un catálogo no aprobado). Una prueba PostgreSQL y una comprobación interactiva móvil filtraron por una condición física ficticia existente; en 390px no apareció scroll horizontal. Compilación aislada final sin errores/advertencias y 7 pruebas PostgreSQL aprobadas; no hubo cambios del modelo ni migraciones nuevas.
- Fase seguridad/móvil **preparada, no activada**: no se halló SSO ni proveedor corporativo configurado en el proyecto; consultar a TI antes de elegir el respaldo Identity. Se añadieron `AccessUser` independiente de `StaffMember` y un `AccessDbContext` separado para aislar la migración de autenticación. `Infrastructure/Security/Migrations/20261028212902_AddIdentityAccess` y el SQL local revisado proponen 7 tablas de acceso y `__AuthMigrationsHistory`, sin modificar las 20 tablas de inventario ni su historial; `dotnet ef migrations list` la informa Pending en la rama aislada. **No se aplicó** a Neon ni a production, no se crearon roles, cuentas ni contraseñas empresariales.
- Roles **provisionales de pruebas** Administrador (lectura/escritura/administración), Sistemas (lectura/escritura) y Consulta (solo lectura); el usuario aprobó estos nombres únicamente para desarrollo, sin resolver DE-020 empresarial. Políticas de servidor en `InventoryService` mediante `IInventoryAccess`, Identity integrada de forma optativa (`Security:EnableIdentity`, deshabilitada por defecto), cookies Secure/HttpOnly/SameSite, bloqueo por intentos, validación de usuario activo, sello y roles vigentes, login/logout HTTP con antiforgery y rate limit, gestión administrativa de creación/desactivación sin registro público y bootstrap explícito posterior a aprobación. En modo local actual se conserva únicamente el acceso de pruebas por loopback; las pruebas de políticas y denegación del servicio no prueban todavía sesiones reales.
- Acceso LAN previsto pero **no habilitado**: activar Identity exige HTTPS, certificado configurado y confiable para los móviles, IP privada en una subred CIDR autorizada y ausencia de exposición en el router; el arranque con Identity sobre HTTP se comprobó rechazado. Manual detallado en `SECURITY.md`. No se configuró certificado ni se realizó prueba física, login/logout real, reconexión móvil o autorización con cuentas Identity: requieren primero cuentas ficticias y HTTPS tras autorización separada.
- `dotnet build InventarioCPR.slnx` en salida temporal aislada: 0 errores y 0 advertencias (la instancia Debug de Rider permaneció intacta); en la fase de preparación previa `dotnet test` pasó 9 pruebas. Ambos modelos EF no tenían diferencias pendientes frente a sus snapshots. La migración Identity se aplicó **posteriormente**, como consta abajo.
- La activación futura de Identity rechaza el arranque si su migración sigue pendiente (consulta de metadatos, sin aplicar tablas). `SECURITY.md` precisa dos vías HTTPS LAN: CA interna confiada en teléfonos o certificado válido para nombre con DNS interno a IP privada; el servidor se vincula solo a la IP privada y comprueba la subred autorizada. No se activó esta ruta ni se probaron usuarios reales.
- Revisión previa a migración de seguridad autorizada solo para lectura: `AccessDbContextFactory` continúa limitado por `-- --auth-test` al endpoint de `test-migracion-inicial` verificado en captura de Neon, distinto de `NeonDirect`; `dotnet ef dbcontext info` mostró `neondb` y `MigrationsHistoryTable=__AuthMigrationsHistory`. `--check-auth-test-schema` confirmó **0/7 tablas Identity y ausencia del historial auth**; el diagnóstico anterior comprobó las 20 tablas de inventario y su historial. El SQL de `AddIdentityAccess` contiene únicamente CREATE TABLE/índices de acceso y registro en historial auth; no altera las tablas `equipment` ni otros objetos del inventario. La migración permanece Pending, sin aplicar; `production` no fue consultada ni escrita durante esta revisión.
- El usuario aprobó **solo para desarrollo/pruebas** los nombres `Administrador`, `Sistemas`, `Consulta` (en vez del anterior `Inventario/Sistemas`); se cambió la constante, opciones de administración, SECURITY.md y prueba de políticas, sin migración nueva ni roles creados en BD. DE-020 empresarial continúa pendiente en BUSINESS_RULES.md.
- `dotnet build InventarioCPR.slnx` en salida temporal: 0 errores/advertencias. Se ejecutaron exclusivamente **5 pruebas de lectura/sin BD** (políticas, denegaciones del servicio, validaciones previas a BD y metadatos PostgreSQL): 5 aprobadas. No se ejecutó la suite completa porque algunas pruebas registran equipos ficticios y esta fase exige autorización antes de cualquier escritura. Login, logout, bloqueo y reconexión reales siguen sin verificar hasta aprobar la migración y crear cuentas de prueba; no se configuró HTTPS móvil ni se activó Identity.
- El usuario autorizó únicamente aplicar `AddIdentityAccess` en `test-migracion-inicial`, **sin autorización para crear cuentas**. Preflight read-only: endpoint pinneado a la rama aislada, `neondb`, 0/7 tablas Identity e historial auth ausente; inventario con 20 tablas e historial propio. Ejecutado `dotnet ef database update AddIdentityAccess --context AccessDbContext --configuration Release -- --auth-test`: EF informó `Done`. Postflight read-only: 7/7 tablas Identity, `__AuthMigrationsHistory` presente, migración listada como aplicada, `InitialInventorySchema` aún aplicada y test de 20 tablas/FK/índices corregido y aprobado. Cuentas=0, roles=0; Identity no activado; no hubo bootstrap ni operaciones en `production`.
- El test anterior que suponía cero cascadas **globales** falló porque las 6 cascadas por defecto de Identity son internas a cuentas/roles; se corrigió para comprobar cero cascadas fuera de tablas `access_*` sin alterar BD. Build aislado final: 0 errores/advertencias. Se ejecutaron 5 pruebas de lectura/sin escritura, todas aprobadas; la suite completa sigue excluida hasta autorizar sus registros ficticios. Login, logout, bloqueo y reconexión siguen sin prueba funcional porque no hay cuentas ni HTTPS local configurados.
- Primer administrador de prueba: el usuario autorizó crear 3 roles y una cuenta **solo si el preflight completo pasa**. Se comprobó con lecturas que `AccessDbContext` apunta al endpoint aprobado de `test-migracion-inicial`, ambas migraciones siguen aplicadas, hay 7 tablas Identity, las 20 del inventario y **0 cuentas/0 roles**. `dotnet dev-certs https --check --trust` confirmó un certificado de desarrollo confiado para localhost, pero `--check-local-identity-config` mostró Identity deshabilitado, bootstrap sin usuario/correo/contraseña, `Inventory:ListenUrl` sin HTTPS y sin certificado explícito configurado. El código actual de Identity exige HTTPS en IP privada y certificado explícito, por lo que no admite todavía la prueba solo en localhost con el certificado dev; la aplicación sigue en HTTP loopback. Según la condición del usuario, **se detuvo el procedimiento antes de cualquier escritura**: no se crearon roles/cuenta, no se habilitó Identity y no se ejecutaron pruebas de sesión. Build aislado del diagnóstico: 0 errores/advertencias.
- Autorización posterior limitada a **adaptar Identity para HTTPS solo en localhost, sin crear cuentas**. Se añadió perfil Rider `https-identity-local` separado del modo LAN futuro; Kestrel usa el certificado de desarrollo existente sin exportarlo ni agregar claves al repositorio. `dotnet dev-certs https --check --trust` lo confirmó. Una instancia temporal compilada escuchó solo en `127.0.0.1:7228` y `::1:7228`: GET `/acceso` devolvió 200 mediante TLS validado por el cliente sin desactivar la validación; solicitudes anónimas a `/inventario`, `/` y `/admin/usuarios` devolvieron 302 hacia login y POST de administración anónimo también fue rechazado. El perfil anterior HTTP de Development siguió sirviendo `/inventario` (200) en loopback. No se habilitó LAN ni se crearon usuarios/roles; login/logout y reconexión con cuentas reales siguen pendientes.
- Build Debug aislado y Release aislado: 0 errores/advertencias; Release compila sin cargar certificado local. Cinco pruebas automatizadas filtradas sin escrituras pasaron (permisos, validaciones y metadatos); se omitió la suite completa porque contiene pruebas que crean equipos ficticios y esta autorización no incluye escrituras. Una instancia temporal HTTPS fue detenida después de verificarla y la instancia Rider no se modificó. Documentado en `SECURITY.md`.
- Primera cuenta administrador de prueba: el usuario autorizó un único administrador y tres roles solo en `test-migracion-inicial`; preflight HTTPS localhost, certificado confiable, fábrica de AccessDbContext limitada al host de prueba, ambas migraciones aplicadas, 7 tablas Identity y 20 de inventario, presencia de tres secretos, 0 cuentas/roles pasó. Se reforzó `SecurityBootstrap` para rechazar cualquier cuenta o rol preexistente. El intento autorizado inició transacción, creó roles provisionalmente y **falló** la creación de cuenta por `PasswordTooShort`; rollback confirmó 0 cuentas y 0 roles. `--check-bootstrap-policy` (solo validadores Identity, sin escritura) devolvió únicamente `PasswordTooShort` sin mostrar valores. Build aislado tras diagnóstico: 0 errores/advertencias. La siguiente acción depende de que el usuario cambie localmente `Security:Bootstrap:Password` por una contraseña ficticia de 14+ caracteres que cumpla la política; no reintentar ni activar Identity/crear cuentas hasta nuevo preflight. El comando bootstrap aún no se retiró porque nunca hubo éxito.
- Tras la corrección local de la contraseña, `--check-bootstrap-policy` la validó sin revelar contenido; nuevo preflight confirmó endpoint de `test-migracion-inicial`, ambas migraciones, 0/0 cuentas/roles y HTTPS localhost confiable. Se ejecutó **una sola vez** `SecurityBootstrap` con `UserManager`/`RoleManager`: postflight de solo lectura confirmó **cuentas=1, roles=3, roles provisionales=3/3, administrador activo con hash y rol=1**. La prueba HTTP por HTTPS localhost (sin imprimir secretos) comprobó denegación anónima del inventario/administración, contraseña incorrecta rechazada, login correcto, acceso administrativo, cookie Secure/HttpOnly/SameSite, logout y nueva denegación. No se creó otra cuenta ni se operó en production; lockout completo de cinco intentos y reconexión Blazor física siguen sin probar.
- Se retiraron `SecurityBootstrap` y el diagnóstico temporal de sesión del código; `--bootstrap-security` ahora falla explícitamente, se eliminaron binarios temporales antiguos del bootstrap y se compiló una versión nueva. La instancia HTTPS final respondió login 200 y rutas anónimas redirigieron (302) a `/acceso`. Builds estándar Debug y Release: 0 errores/advertencias; 5 pruebas filtradas sin escrituras aprobaron (la suite completa genera fixtures de inventario y no se repitió). El puerto HTTPS temporal 7228 quedó libre para Rider. El usuario debe eliminar manualmente en Manage User Secrets `Security:Bootstrap:Password`, `Security:Bootstrap:UserName` y `Security:Bootstrap:Email` sin afectar la contraseña ya hasheada de Identity. No se abrió LAN ni Firewall.
- Preparación Wi-Fi **sin activación**: ruta IPv4 predeterminada e interfaz activa Wi-Fi Realtek RTL8852BE en `192.168.3.70/24`, gateway `192.168.3.1`; `192.168.56.1` corresponde al adaptador VirtualBox host-only. La red Wi-Fi está clasificada Public y Windows Firewall habilitado; 7443/TCP libre, pero la lectura de reglas existentes para ese puerto dio AccessDenied (no se confirma ausencia de reglas). Se añadió perfil separado `https-identity-lan` para la IP privada y puerto 7443 con red permitida `192.168.3.0/24`, sin modificar los perfiles existentes; `--check-lan-preparation` confirmó `Inventory:LanAccessApproved=False` y certificado explícito ausente, condiciones obligatorias antes de cualquier bind LAN. No se creó certificado ni se abrieron puertos de Firewall/router, no se configuró LAN, no se escribió a Neon/production. `SECURITY.md` detalla SAN/DNS/CA pública vs interna, confianza Android/iOS, VLAN/aislamiento AP, regla Firewall propuesta para IP de un solo teléfono y reversión. Build aislado: 0 errores/advertencias; 5 pruebas filtradas sin escrituras aprobadas. HTTPS localhost respondió 200 en `/acceso` con validación TLS y `/inventario` anónimo 302 a login; instancia temporal detenida. No se probó conexión desde un teléfono físico.
- Solicitud de login predeterminado Rider: `Program.cs` usa Identity por defecto; `MainLayout` también usa el mismo default para mostrar la cuenta en vez de «Pruebas — Acceso local». Perfiles `http` (nombre heredado) y `https` ahora usan HTTPS localhost:7228 con Identity; se conserva `https-identity-local`. Sin Identity solo arranca `anonymous-tests-local` con opt-in explícito en Development y bind exacto `127.0.0.1:5275` (comprobado); intentos sin opt-in, bind localhost y modo anónimo en Production fueron rechazados. Production/Render en general siguen fallando cerrados hasta configurar despliegue seguro detrás de proxy; no se desplegó ni subió a GitHub. Se confirmó certificado dev confiado; el nuevo binario en HTTPS respondió login 200 y redirigió peticiones anónimas a `/`, `/inventario` y `/admin/usuarios` con HTTP 302. Builds aislados Debug y Release: 0 errores/advertencias; 5 pruebas filtradas sin escrituras aprobadas. El login/logout autenticado del administrador se verificó en fase previa y no se repitió tras este cambio de default. Sigue escuchando en 127.0.0.1:5272 una instancia vieja de Rider (PID observado 38668): debe detenerla el usuario para que no vea el comportamiento anterior; no se cerró proceso ajeno.
- Incidencia de login: el usuario ingresó el correo en un formulario que únicamente buscaba `UserName`; se corrigió para admitir ambos mediante `FindByNameAsync`/`FindByEmailAsync`. La prueba PostgreSQL confirmó que el usuario y correo de la cuenta existente son distintos y ambos se resuelven; Chrome headless confirmó POST `/acceso` con antiforgery y error controlado para un usuario inexistente, sin probar la contraseña real. La instancia Rider en 7228 bajo JetBrains.Debugger.Worker se quedó sin responder incluso en GET; se detuvo solo ese proceso tras comprobar que no tenía conexiones activas. Una copia aislada y un arranque nuevo desde el binario estándar devolvieron login 200, inventario anónimo 302 y POST inexistente 302. `--check-auth-test-schema` confirmó 1 cuenta/3 roles, administrador activo, 0 intentos fallidos y 0 bloqueos.
- La contraseña de bootstrap ya fue retirada de User Secrets, pero cambiarla no cambia el hash de Identity. Se preparó un restablecimiento CLI **temporal y todavía no ejecutado con éxito** (`LocalAdminPasswordReset`), limitado a Development HTTPS localhost, una cuenta Admin activa y tres roles en la rama de pruebas; utiliza token de `UserManager`, sin contraseña en argumentos ni salida. El usuario publicó una contraseña en el chat; no se usó. El intento falló antes de escribir porque `Security:PasswordReset:NewPassword` no existe en la configuración cargada; DB permaneció 1/3 y sin bloqueo. Se le indicó introducir una contraseña **nueva y distinta** en Manage User Secrets bajo `Security` → `PasswordReset` → `NewPassword`; retirar herramienta y secreto después del primer éxito. Build aislado y estándar Debug: 0 errores/advertencias; 5 pruebas filtradas de políticas, metadatos y búsqueda por correo pasaron. Recuperación real y prueba del login válido siguen bloqueadas hasta que el usuario configure el secreto nuevo localmente.
- Se añadió comprobación segura `--check-password-reset-config` que solo imprime presencia booleana del nuevo secreto; tras nueva compilación Debug sin errores/advertencias devolvió **False**. No se ha ejecutado otra vez el restablecimiento, no hay cuentas nuevas ni cambio de hash. El usuario debe guardar el nuevo secreto bajo esa ruta exacta en Manage User Secrets antes de continuar.
- Recuperación terminada: un diagnóstico de nombres de claves sin valores reveló `Security:Bootstrap:Password` presente y `Security:PasswordReset:NewPassword` ausente; el usuario confirmó que el valor local era nuevo, no publicado en chat. Se transfirió ese valor dentro de User Secrets fuera del repo sin mostrarlo y se borró Bootstrap; después `UserManager.ResetPasswordAsync` actualizó exclusivamente el hash del único administrador en `test-migracion-inicial`. La prueba HTTPS local inició sesión por correo y por usuario usando el valor en memoria desde User Secrets, accedió a `/inventario` y `/admin/usuarios`, verificó cookie segura, logout y redirección anónima. Se eliminó el secreto `PasswordReset:NewPassword` de User Secrets, se retiraron herramientas temporales de transferencia/reset/prueba del código y el antiguo DLL temporal; ninguna clave temporal queda en la configuración cargada. Postflight: 1 usuario, 3 roles, administrador activo, 0 intentos fallidos y 0 bloqueos. Build estándar Debug y Release: 0 errores/advertencias; 4 pruebas filtradas sin escrituras pasaron. La versión final en HTTPS localhost sirvió login 200 e inventario anónimo 302. `production`, Cloudinary y LAN no se modificaron.
- Incidencia repetida de timeout: otra instancia Rider `InventarioCPR.exe` bajo JetBrains.Debugger.Worker escuchaba en 7228 sin responder GET `/acceso`; CPU inmóvil, cero conexiones establecidas y `dotnet-stack` sin respuesta. Se detuvo solo ese proceso, no Rider. Se inició el binario actual sin depurador **en el mismo puerto HTTPS 7228**: GET login 200 y Chrome/Playwright confirmó token antiforgery, POST de usuario inexistente 302 con error controlado. El usuario probó entonces su cuenta real y confirmó acceso al inventario. No había puertos distintos entre login e inventario; el bloqueo era la instancia depurada observada. La instancia externa sin depurador PID 19388 permanece en ejecución para el usuario; debe cerrarse antes de arrancar Rider Run en el mismo puerto. No se cambió código, contraseña, DB ni roles en esta comprobación.
- Preparación para repositorio privado: la carpeta no tenía `.git`, historial ni remoto. Se añadieron `.gitignore` y `.dockerignore` para excluir salidas, estado IDE/agentes, User Secrets, `.env`, certificados/claves, logs, resultados y capturas; no se hallaron `secrets.json`, `.env`, certificados ni claves privadas dentro del proyecto. La auditoría de código/configuración encontró solo nombres de claves y ejemplos con placeholders, no credenciales literales. `.opencode/MEMORY.md` se conserva como documentación privada, pero dejó de publicarse como contenido de la aplicación; `.codex` queda excluido por contener rutas personales.
- Preparación Render sin despliegue: se añadió Dockerfile multi-stage .NET 10/Linux no-root, soporte estricto para `PORT`, HTTP interno detrás del proxy HTTPS de Render, forwarded headers antes del pipeline, `AllowedHosts` obligatorio, `/healthz`, conexión Production separada `ConnectionStrings:Database` con TLS VerifyFull y claves Data Protection en ruta persistente. Desarrollo y `launchSettings.json` permanecen en HTTPS 7228 sin cambios. Production solo admite `Deployment:Provider=Render`; Identity sigue obligatoria y las escrituras Production requieren opt-in explícito. No se configuraron variables reales, no se conectó a Production, no se ejecutaron migraciones y no se alteró Cloudinary.
- Seguridad de pruebas: seis pruebas que consultan o escriben PostgreSQL usan ahora `DatabaseFactAttribute` y quedan omitidas salvo opt-in exacto para `test-migracion-inicial`; la prueba que conserva fixtures tiene una variable separada. El hostname Neon antes codificado se sustituyó por `NeonMigrationTest:ExpectedHost` de User Secrets, manteniendo comparación con la conexión aislada y rechazo de `NeonDirect`. `dotnet restore` pasó; build Release tras los cambios: 0 errores/advertencias; `dotnet test` normal: 6 aprobadas, 6 omitidas, sin conexión a PostgreSQL. Docker no está instalado en esta computadora, por lo que no se construyó la imagen; `dotnet publish` sí terminó y la salida no contiene PDB, configuración Development, archivos OpenCode, secretos ni certificados. `DEPLOYMENT.md` documenta GitHub privado, primer commit/push futuro, variables Render, disco, WebSockets, secretos y bloqueos de Production.
- Primer intento Render: el contenedor compiló pero cerró antes de consultar Neon porque no se había añadido la variable personalizada `Deployment__Provider=Render`; no hubo migraciones ni escrituras. La documentación oficial confirma que Render proporciona `RENDER=true`, `RENDER_EXTERNAL_HOSTNAME` y puerto predeterminado 10000. Se eliminó esa dependencia manual: Production detecta la plataforma con sus variables nativas, restringe automáticamente el host, usa `PORT` o 10000 y la imagen define `/var/data/keys`. Una simulación Production con las variables nativas superó la detección y llegó al siguiente guard esperado, ausencia de `ConnectionStrings:Database`, sin conectar a una base. Build Release: 0 errores/advertencias; pruebas seguras: 6 aprobadas y 6 PostgreSQL omitidas. Se mantienen fail-closed Identity, conexión Production, migraciones pendientes y configuración secreta externa.
- Navegación posterior al login corregida y publicada en `main` (`1e9de3d`): `SecurityEndpoints` ignoraba `ReturnUrl` y redirigía todo éxito a `/inventario`. GET `/acceso` ahora normaliza y transporta el destino en un campo oculto; POST lo conserva en errores y usa `LocalRedirect` en éxito. `/` vuelve a Inicio, `/inventario` vuelve al inventario, una ruta profunda local conserva query y acceso directo a `/acceso` usa `/`. Destinos vacíos, absolutos, `//`, `/\` o con controles caen en `/`, evitando open redirects. El router, Home y NavMenu no tenían redirección automática y no cambiaron. Build Release: 0 errores/advertencias; 11 pruebas específicas aprobadas; suite segura: 17 aprobadas y 6 PostgreSQL omitidas, sin conexión a Neon.
- En la verificación pública del commit de ReturnUrl, los cuatro destinos protegidos conservaron correctamente su ruta, pero una URL inexistente devolvió 500 vacío. `UseStatusCodePagesWithReExecute("/not-found")` duplicaba el `NotFoundPage` del Router y reejecutaba hacia un componente dentro del endpoint global protegido. Se retiró únicamente esa reejecución redundante para que Blazor/ASP.NET produzcan el 404 nativo sin bucle; requiere comprobar el resultado tras el siguiente despliegue.
- Regresión observada después del despliegue: un navegador que llegó al login con `ReturnUrl=/salir` autenticó correctamente y luego hizo GET `/salir`, endpoint exclusivamente POST, resultando en 405. `NormalizeReturnUrl` rechaza ahora `/salir` y `/acceso` (incluidos query y slash final) como destinos de login y usa `/`; se añadieron cuatro casos de prueba específicos. No cambia el POST antiforgery de logout ni la invalidación de sesión.

## 12. Próximas tareas

1. Resolver las decisiones empresariales pendientes de `BUSINESS_RULES.md`.
2. Revisar los resultados de la prueba en `test-migracion-inicial` y aprobar explícitamente antes de aplicar a `production`.
3. Preparar el proceso de importación de Excel sin inventar datos.
4. Resolver las reglas pendientes antes de habilitar operaciones funcionales.
5. Aprobar identidad/autorización empresarial, MFA y auditoría antes de datos reales/acceso público; completar atributos técnicos por categoría tras su aprobación.
6. Implementar fotografías.
7. Implementar asignaciones.
8. Implementar mantenimientos y gastos.
9. Implementar reportes.

Antes de habilitar operaciones, resolver las decisiones pendientes identificadas en BUSINESS_RULES.md. Los tres mínimos de alta ya están confirmados (DE-002 resuelta). El formato de código automático futuro, moneda BOB, zona horaria America/La_Paz, catálogos de estado y roles preliminares continúan como propuestas no aprobadas.

El modelo técnico versionado y los atributos tipados tienen estructura de persistencia, pero DE-025 a DE-028 siguen pendientes de definición empresarial y validación de servicios antes de registrar datos reales. La ficha de `/inventario` guarda los campos habilitados solo en la rama de pruebas; los atributos especializados, fotos, responsable y compra siguen como vistas previas.

## 13. Protocolo de actualización

Actualizar esta memoria cuando:
- Se confirme una decisión técnica.
- Se complete una funcionalidad y se verifique.
- Se resuelva un problema importante.
- Cambie la arquitectura.
- Aparezca una limitación relevante.

Al actualizar:
1. Verificar el estado real del código.
2. Modificar la sección correspondiente.
3. Añadir decisiones importantes.
4. Marcar pendientes completados.
5. No duplicar información.
6. No inventar resultados de pruebas.
7. No almacenar contraseñas ni secretos.

Mantener un historial resumido y útil. Evitar registrar cada cambio de código.

## 14. Relación con AGENTS.md

AGENTS.md contiene las reglas permanentes.

MEMORY.md contiene el estado y las decisiones del proyecto.

Si hay diferencias entre lo documentado y lo implementado, inspeccionar el código y señalar la discrepancia.

No modificar decisiones importantes sin informar al usuario.

`CLAUDE.md` (raíz del proyecto y del repositorio) solo importa AGENTS.md para Claude Code; no contiene reglas propias.

## Mantenimiento de esta memoria — 07/12/2026

- Con autorización del usuario se retiró la sección «Verificación de memoria», añadida en `37f126d`. Era una pregunta de comprobación de carga dirigida al agente, con un código de prueba que no aparecía en ninguna otra instrucción, configuración o código del repositorio. No contenía reglas, estado ni decisiones del proyecto.
