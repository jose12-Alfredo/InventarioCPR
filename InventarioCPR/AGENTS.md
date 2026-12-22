# Instrucciones permanentes de InventarioCPR

## Neon de pruebas — actualización completada el 21/12/2026

- Validación funcional posterior autorizada (§17 de `MAINTENANCE.md`): conservar `MNT-000001`, dos gastos y dos evidencias ficticias. No repetir las altas. Los perfiles se probaron con Identity local. El 22/12 se autorizó solo el octavo commit local: búsqueda literal, condición final al consultar, distribución mensual, prueba y documentación. Sin autorización de publicación.

- Autorización posterior al ensayo: `MaintenanceModule` y `MaintenanceUploadJournal` **ya aplicadas** con `3a8d087` solo en `test-migracion-inicial` (`br-flat-smoke-b4kdmosq`). No repetir. Cero pendientes; 1705 filas anteriores conservadas. Respaldo cifrado aplazado expresamente para esta operación de pruebas. `inventariocpr_app` no existe: permisos sin validar. Sin autorización para crear cuentas, cambiar credenciales o publicar. Evidencia: `MAINTENANCE.md` §§15–16. Las restricciones anteriores sobre estas dos migraciones son históricas para esta rama.

## Autorización posterior — 21/12/2026

- El usuario autorizó guardar en Git local las mejoras de Mantenimiento (`f4839a3`) y el historial por activo con duración completa. Autorizó después desarrollar la consulta por persona (lámina 06) en local. Sin push ni servicios remotos. Esta autorización sustituye las restricciones anteriores solo en ese alcance.

## Módulo de Mantenimiento — en desarrollo local, 18/12/2026

- El usuario pidió el módulo completo (resumen, planificación mensual y anual, historial, configuración, formulario, gastos, evidencias, reportes). **Solo local: sin commit ni push sin su autorización, sin Render ni Neon, sin despliegues.** La migración nueva se prueba solo en PostgreSQL local desechable.
- Decisiones del usuario (18/12), no volver a preguntarlas:
  - **Condición final:** se guarda siempre en el mantenimiento. La casilla «Actualizar la condición actual del activo» viene marcada solo si se registraron condición física y operativa; si se confirma, crea una inspección vinculada en la misma transacción. Nunca sobrescribe una inspección más reciente ni toca disponibilidad o asignaciones.
  - **Documentos:** fotos y PDF (máx. 10 MB) con el almacenamiento existente y acceso controlado; en local, almacenamiento falso.
  - **Correcciones de completados:** Administrador y Sistemas, con motivo, actor, fecha, campos, valores anteriores y nuevos; historial consultable. No se eliminan completados ni su auditoría. Permisos comprobados en el servidor. Sin restricción por empresa (no existe).
  - **Elegibilidad:** solo activos definitivos, libres u ocupados; borradores excluidos. Regla centralizada y preparada para el futuro módulo de bajas; no crear estados ficticios.
- Implementado y verificado en local (detalle, evidencia y límites en `MAINTENANCE.md`; regla RN-144). La migración no se aplicó fuera de PostgreSQL local.
- Revisión del 18/12, autorizada por el usuario. Ya hecho:
  - programación individual sin tocar el plan;
  - contexto en la fecha real de inicio, nunca con datos actuales;
  - «Sin información histórica» distinto de libre;
  - completado manual con justificación;
  - última modificación;
  - DD/MM/AAAA fijo;
  - correctivos sin lista;
  - pruebas en modo servidor UTC.
- Última revisión pedida por el usuario el 21/12 (seis puntos), hecha en local:
  - preventivos proyectados en la vista anual y mensual, solo lectura: nunca guardarlos ni contarlos en las estadísticas;
  - aviso de trabajo repetido con confirmación auditada;
  - migración y reversión probadas sobre copias locales: revertir = código anterior y conservar las tablas, nunca `Down` sin respaldo;
  - fallas de almacenamiento sin archivos sueltos ni pérdida de lo escrito;
  - aviso `_session` de WebKit: consulta cancelada al salir de la página, no es un fallo.
  Suite 257/0/10 en modo normal y UTC. Evidencia en `MAINTENANCE.md` §11.
- **Autorización del 21/12:** el usuario revisó las capturas y la documentación y autorizó **solo un commit local** del avance. **Push a `main` no autorizado todavía**; tampoco Render ni Neon. Antes de integrar pidió: respaldo y restauración de evidencias (crítico), limpieza persistente de archivos huérfanos, planificación mensual y anual más compacta en celular, e indicadores del mes separados de los acumulados.
- Commit local hecho: `25b6c7d`. Las cuatro mejoras están implementadas y verificadas en local, **posteriores a ese commit y sin commit propio** hasta que el usuario lo autorice. Evidencia y límites en `MAINTENANCE.md` §12. Al continuar:
  - un respaldo sin algún archivo es incompleto y debe advertirse; nunca devolver éxito;
  - todo archivo de evidencia se anota en `maintenance_uploads` antes de enviarlo; no volver a una lista en memoria ni borrar archivos sin anotación;
  - no sumar ni mezclar indicadores del mes con acumulados; un trabajo cuenta en el mes en que se programó;
  - Cloudinary real probado el 21/12 con archivos ficticios y autorización («Sí, empieza»): los PDF usan siempre su nombre con «.pdf» y se leen con la descarga privada. No volver a las direcciones de entrega para PDF ni cambiar la configuración de la cuenta. Evidencia en `MAINTENANCE.md` §14. Commit local autorizado el 21/12 («Sí, autorizo»); **push sin autorizar**.

## Historial de asignaciones por activo — local, 21/12/2026

- El usuario pidió ver al responsable actual y a los anteriores sin abrir secciones adicionales (láminas 01 a 05). **Solo local: sin commit ni push, sin Render ni Neon, sin migraciones ni cambios en las reglas de custodia. Esperar su aprobación visual.**
- Un solo componente, `AssetCustodyHistory`, para el expediente y la página Asignaciones; no crear otro historial. Solo lectura, con los datos guardados en cada período: nunca completar con datos actuales. Sin registros se dice «Sin asignaciones registradas», no que el activo nunca se usó.
- Fechas en DD/MM/AAAA y hora de Bolivia, también al escribirlas. La fecha efectiva y la de registro se muestran por separado.
- Fase 3 (lámina 06), en local desde el 21/12. **Aprobada visualmente por el usuario el 21/12** («Sí, apruebo») tras revisar las capturas; no rediseñarla sin necesidad. **Commit local autorizado el 21/12 («Sí, autorizo los dos commits locales, sin push»). Push sin autorizar.** El usuario aprobó («Sí, impleméntala») pasar la consulta a una pestaña propia, `Activos | Personas | Empresas y áreas`, con las correcciones de la auditoría. Al continuar:
  - una persona se consulta por ID y en `?persona=ID`; la búsqueda nunca va en la dirección, queda en `sessionStorage`;
  - solo lectura y sin agrupar períodos repetidos; el detalle es un solo componente, `CustodyDetail`, para activo y persona;
  - las altas y ediciones de personas usan `ContextDirectoryEditor` desde «Personas»; no volver a poner Trabajadores en Empresas y áreas;
  - un fallo al cargar más nunca borra lo ya mostrado;
  - buscar personas o catálogos siempre con `DirectorySearch.Matches` (sin tildes ni orden).
  No comenzar respaldo real con Cloudinary, migraciones en Neon, publicación, bajas ni reportes sin consultar. Evidencia y límites en `ASSIGNMENT_HISTORY.md`.

## Regla permanente — cambios sin guardar

- Todo formulario que pueda perder lo escrito usa `Components/Shared/UnsavedChanges.razor`; nunca `NavigationLock` directo, que no se entera de los enlaces ni de «Atrás». `UnsavedChangesTests` lo comprueba.
- `js/unsaved-changes.js` se carga siempre antes que `blazor.web.js`. Se pregunta una sola vez y cancelar conserva lo escrito. Corregido en local el 21/12; commit local autorizado por el usuario el 21/12 («Sí, autorizo»). **Push sin autorizar.** Evidencia en `ASSIGNMENT_HISTORY.md`.

## Panel «Columnas» de Inventario — en GitHub, 18/12/2026

- El usuario envió una foto de cómo quiere el panel: lateral derecho, alto completo, página oscurecida, casillas y botón «Aplicar». Tras ver las capturas, el usuario autorizó subirlo («Sí, subilo», 18/12): commit y push a `main`. **Sin Render ni Neon**: la publicación en Render la hace el usuario.
- Las casillas son un borrador: la tabla cambia y la cuenta guarda solo con «Aplicar»; ×, Escape o clic fuera descartan. Sigue siendo un popover nativo; el foco entra al abrir y vuelve a «Columnas» al cerrar (Safari no enfoca botones al hacer clic). Evidencia en `INVENTORY_COLUMNS_PANEL.md`.

## Arranque de Inventario — en GitHub, 18/12/2026

- El usuario informó botones desactivados con doble carga y un cuelgue al elegir una categoría principal. Autorizó corregirlo en local («Sí, hacelos»). Commit y push a `main` autorizados por el usuario el 18/12 («Haz commit…», «Sí, subilo»). **Sin Render ni Neon**: la publicación en Render la hace el usuario.
- La vista previa del servidor no consulta datos (`RendererInfo.IsInteractive`); la versión en vivo los lee una vez. Los controles se activan solo con la conexión y los datos listos. No volver a pasar datos con `PersistentComponentState`: con 25 filas y las listas supera los 32 KB de SignalR y cierra la conexión.
- El cuelgue no se reprodujo: no presentarlo como resuelto. Evidencia y límites en `INVENTORY_STARTUP_FIX.md`.

## Rediseño del listado de Inventario — aprobado y en GitHub, 15/12/2026

- Autorización posterior 15/12: tras revisar las capturas, el usuario pidió «aber desplegalo». Se autoriza commit/push de esta fase a `main`, excluyendo `design_referencias/`, capturas y archivos privados. Supera solo la prohibición de commit/push descrita debajo. **No intervenir en Render ni Neon**: la publicación en Render la hace el usuario a mano.
- El usuario pidió rediseñar Inventario según su maqueta (computadora, tablet y celular) con el sistema C&P. **No hacer commit ni push, no intervenir en Render ni Neon y no modificar servicios remotos. Esperar su aprobación visual.** Sin Exportar ni Notificaciones. Sin cambios de base de datos ni de reglas de negocio.
- Implementado en `TechnicalFormPreview` y `InventoryAssetCard Detailed`:
  - un solo bloque de filtros con «Más filtros» y contador; en modo compacto, «Filtros», con el ancho decidido por `ResizeObserver`;
  - cápsulas rápidas y enlace aparte «Gestionar asignaciones»;
  - tabla de diez columnas; tabla priorizada por debajo de 67rem; tarjetas por debajo de 40rem;
  - menú ⋮ de fila;
  - el botón y el título del formulario se llaman «Registrar equipo».
- Los campos cerrados se retiran del DOM, sin `display:none`. Los menús de fila se renderizan fuera de la tabla y de las tarjetas (WebKit 26). Las filas ya no reciben foco: el teclado usa el ojo o el menú.
- Evidencia y límites en `INVENTORY_REDESIGN.md`.

## Histórico — completar reutilización y corregir WebKit26, local14/12

- Autorización posterior14/12: el usuario aprobó la entrega y pidió «subilo». Se autoriza commit/push de esta fase a `main`, con pruebas y Markdown, excluyendo `design_referencias/`, capturas y archivos privados. Supera únicamente la prohibición de publicación de esta fase descrita debajo. Sin Render ni servicios remotos; herencia fuera de alcance.

- Usuario autorizó implementar «Guardar en biblioteca» individual/múltiple, deduplicación/conflictos, conservación completa de configuración y origen y versiones existentes. No comenzar herencia ni mejoras globales. **Sin commit/push ni servicios remotos hasta aprobación visual.**
- Implementado con `LibraryExport.cs`, escritor compartido `SaveLibraryCore` y `LibraryExportDialog`; RN-143. Bloqueo/revisión/recibo/auditoría, equivalencias completas incluyendo inactivos, lote atómico. No vincular ni editar el origen al exportar.
- Causa de bloqueo móvil reproducida: popover nativo `cat-tree-menu` dentro del árbol que cambia a display:none. Panel reubicado fuera del contenedor colapsable, sin quitar acciones. Regresión DOM vuelve a bloquear; corrección funciona. No volver a colocar popovers dentro de ese árbol. Detalles y límites en `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`.
-191/0/10suite Release;35/35regresiones finales;24estados de matriz en Chromium/WebKit26 y seis tamaños sin incidencias/Axe; recorrido completo y recuperación/teclado/foco correctos. Datos ficticios locales conservados. No migraciones nuevas. Capturas `library-export-*`.

## Histórico — verificación de categorías y reutilización previa, 14/12/2026

- Pedido de crear3principales×3subcategorías ejecutado en base local nueva con Identity. Copia ficha→ficha, conflictos, edición independiente y biblioteca versionada comprobados; datos conservados, sin servicios remotos. Ver `CATEGORY_REUSE_VALIDATION_20261214.md`.
- La prueba inicial no incluía exportación ni herencia. La exportación se implementó después, en la fase superior; **herencia sigue sin implementar**.
- Bloqueo inicialmente sin causa: diagnóstico y corrección posteriores en `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`. La prueba usa Identity, a diferencia del anfitrión del rediseño anterior. No atribuir incidencias a red/hardware sin evidencia.

## Regla permanente — producción y datos reales

Aprobada por el usuario el 10/12/2026. Rige **desde el momento en que se registre el primer activo real** y no admite excepciones por conveniencia:

- **Producción nunca será un entorno de pruebas.**
- **No se eliminarán datos empresariales para ejecutar pruebas.**
- **Las migraciones se validarán primero en desarrollo.**
- **Las modificaciones en producción requerirán autorización.**
- **Los respaldos y la recuperación deberán estar contemplados.**

Aplicación: estrategia, variables por entorno, orden y rutina en `PRODUCTION_SETUP.md`. Los datos reales irán a un proyecto Neon nuevo y vacío; la base actual queda para desarrollo y pruebas, sin borrarla ni copiar sus activos. Las pruebas automatizadas nunca deben poder alcanzar la base real. No asumir que todos los datos remotos siguen siendo ficticios: confirmar el destino antes de cualquier escritura.

## Trabajo vigente — preparación para la operación real, 10/12/2026 (en GitHub)

- Usuario autorizó **preparar localmente** los cambios de código previos a la puesta en marcha. Siguen prohibidos: servicios remotos, crear el proyecto operativo en Neon, modificar Cloudinary, Render o credenciales reales, ejecutar migraciones remotas y eliminar información. Cada paso remoto de `PRODUCTION_SETUP.md` requiere su propia autorización.
- Migración `20261210172516_OperationalReadiness` **ya aplicada** el 10/12 en Neon `test-migracion-inicial` («Sí, actualizar pruebas») y base marcada `Pruebas` de forma permanente; 44 tablas y 1656 filas conservadas, cero pendientes. No repetirla ni modificarla. Commit y push a `main` autorizados por el usuario el 10/12 («Sí, ya lo apagué»), con Auto-Deploy apagado en Render según confirmó. La publicación en Render la hace el usuario a mano.
- También incluye expandir y contraer en Categorías (evidencia en `SUBCATEGORIES.md`).

- Publicada en Render y recorrida por dentro el 10/12 en solo lectura con la sesión del usuario: Inventario, búsqueda, expediente con foto, Categorías, Asignaciones y cuentas funcionan. No se probó guardar.
- Después, usuario autorizó («Sí, corregir») actualizar Inicio y alinear Inventario; subido a `main` el 14/12 junto con el rediseño, sin publicar en Render.

## Regla permanente — entornos, pruebas y actualizaciones

- **Identidad de la base.** Cada base lleva una ficha permanente (`database_identity`: `Produccion` o `Pruebas`, más un identificador). La aplicación la compara con `Operation:Environment` y `Operation:DatabaseId` antes de iniciar. No debilitar esa comprobación ni deducir el entorno por el nombre de la base o del servidor.
- **Pruebas.** Toda prueba obtiene su base desde `InventarioCPR.Tests/TestDatabase.cs`; no leer conexiones, User Secrets ni servidores en otro archivo. `EnvironmentSeparationTests` lo comprueba sobre el código fuente. Una base marcada `Produccion` se rechaza siempre.
- **Categorías.** Los dos niveles los impone PostgreSQL. No evitar los triggers ni cambiar `ParentId` o `CategoryId` con `RepeatableRead`. La clasificación histórica la escribe la base al insertar la revisión; nunca rellenarla ni corregirla con la categoría actual.
- **Cuentas.** Solo ASP.NET Core Identity. No crear contraseñas, sesiones ni permisos paralelos.
- **Migraciones nuevas.** Solo agregan. Nunca eliminar ni reinicializar la base operativa como parte de una actualización. Una migración con tablas nuevas debe funcionar con la cuenta limitada `inventariocpr_app`, que no puede borrar ni cambiar estructura; si un módulo necesita borrar filas, declararlo en `Setup.PermitAsync` y justificarlo.
- **Respaldos.** Usar `InventarioCPR.Operations`. Toda actualización de producción respalda antes, con fotografías originales incluidas. Nunca guardar respaldos, conexiones ni contraseñas dentro del repositorio.
- **Rutina para cada módulo nuevo:** desarrollo local → datos ficticios → respaldo → validación de la migración → publicación autorizada → comprobación. Detalle en `PRODUCTION_SETUP.md`, sección 8.
- Estas reglas valen igual para Claude y Codex: ambos leen este archivo.

## Sistema de diseño C&P — rediseño en GitHub (14/12/2026)

- El usuario pidió rediseñar Categorías y fichas según su maqueta y fijar el sistema de diseño de todos los módulos: morado #8642DA, grafito #1B232A, Inter, Lucide, radio 8 px, controles de 40–44 px y espaciado de 4 px. **Sustituye** la paleta #6D0DFF/naranja/Aptos. Tokens y componentes en `wwwroot/css/design-system.css`, documentados en `DESIGN.md`; módulos nuevos los reutilizan en vez de crear estilos propios.
- Mover una categoría siempre pide confirmación con ubicación actual/nueva y consecuencias. No hay herencia: solo etiquetas «Propia» y «Biblioteca». Se conserva intacto el panel de importación (Fase 1).
- Evidencia y límites en `DESIGN_SYSTEM_REDESIGN.md`. Inicio, Inventario, Asignaciones y `AccountPages.cs` solo heredan paleta y fuente; migrarlos requiere su propia fase.
- Commit y push a `main` autorizados por el usuario el 14/12 («subí el rediseño igual»), junto con los ajustes de Inicio e Inventario que comparten archivos. **Sin Render, Neon ni servicios remotos**; la publicación en Render la hace el usuario. «No intervengas en Render.»

## Reutilizar características — Fase 1 aprobada y en GitHub (14/12/2026)

- Usuario aprobó la propuesta en dos fases y autorizó **solo la Fase 1** en local. Ya implementada: en «Agregar desde biblioteca», las opciones «Elementos guardados» y «Desde otra categoría o subcategoría». Detalle y evidencia en `FORM_IMPORT.md`; regla RN-142.
- Se copia solo la configuración, nunca valores. El origen no cambia. El mismo nombre no basta: los conflictos se muestran y no se importan. Todo o nada, con recibo idempotente y revisiones. Reutilizar `BindCore`; no duplicar sus validaciones. Sin migraciones.
- **Fase 2 (herencia administrada desde la principal):** aprobada solo como concepto; no implementarla hasta que el usuario revise la Fase 1. Entonces: actualizar RN-130, no heredar configuraciones antiguas sin autorización y probar la migración primero en local.
- El usuario **aprobó la Fase 1 visual y funcionalmente el 14/12** («Sí, apruebo») tras revisar las capturas `final-importar-*`. Commit y push a `main` autorizados el 14/12 («Sí, prepáralo»), solo con la Fase 1, separada del rediseño de Categorías que sigue en curso en otra sesión. Sin publicar en Render ni tocar Neon o servicios remotos. La Fase 2 necesita su propia autorización.

## Categorías y subcategorías — migrada y publicada

- Selector jerárquico `CategoryPicker` (Fase B): aprobado visual y funcionalmente por el usuario el 14/12 y subido a `main` (`5b71c4c`). El usuario pidió **no publicarlo en Render**; sin migraciones ni cambios Neon/Cloudinary/DP/credenciales. El registro solo ofrece categorías finales activas y nunca elige solo; las inactivas existentes se conservan. Protección ante desconexiones pendiente y solo documentada (`CONNECTION_INTERRUPTIONS.md`).

- Usuario aprobó 10/12 («Sí, implementar») dos niveles: categoría principal › subcategoría. La ficha, activos, códigos, fotos e historial siguen en la categoría del activo; una principal con subcategorías solo agrupa y nunca recibe activos. No agrupar automáticamente: decide el usuario. Reglas y evidencia en `SUBCATEGORIES.md` (suite 136/0/10, ambos motores, seis tamaños).
- Los nombres de categoría ya **no son únicos globalmente**: buscar siempre por ID; un nombre ambiguo pide elegir. Al editar una categoría conservar `ParentId`.
- Migración `20261210151642_CategoryParents` **ya aplicada** el 10/12 en Neon `test-migracion-inicial` («Sí, aplicar en Neon»), 44 tablas conservadas y cero pendientes; no repetirla ni modificarla. Publicación a `main` autorizada por el usuario el 10/12 («Sí, súbelo»), sin deploy manual ni cambios Render/Cloudinary/DP/credenciales; el push puede activar el Auto-Deploy existente. Fases nuevas requieren su propia autorización.

## Tabla de Inventario sin recortes — publicada

- Usuario pidió 07/12 mostrar todo completo en la tabla de Inventario. Solo CSS: sin elipsis/nowrap/overflow oculto en código, nombre, empresas y condición; la condición envuelve también en tarjetas y expediente. Conservar nueve columnas, anchos, tarjetas e identidad. Evidencia en `INVENTORY_TABLE_CONTAINMENT.md`. Publicación a `main` autorizada por el usuario el 07/12 («Sí, súbelo»), sin deploy manual ni cambios Render/Neon/Cloudinary/DP/credenciales; el push puede activar el Auto-Deploy existente.

## Área efectiva única — validada y publicada

- Usuario aprobó 07/12 una sola **Área**: ocupado = área actual del responsable; libre = área propia opcional del activo; al devolver queda **sin área** (opción B). Cambiar el área de una persona actualiza sus activos sin escribir en ellos. Empresas, sede y ubicación siguen independientes. Sin migración: se reutilizan `staff_members.AreaId` y `equipment.OwnerAreaId`.
- No volver a pedir un área al asignar/transferir ni permitir cambiarla con el activo ocupado. No reescribir áreas de custodias anteriores. Detalle y verificación en `EFFECTIVE_AREA.md` (suite 127/0/10, 12 combinaciones de navegador, recorridos en ambos motores). Publicación a `main` autorizada por el usuario el 07/12, sin deploy manual ni cambios Render/Neon/Cloudinary/DP/credenciales; fases nuevas requieren su propia autorización.

## Listado de Asignaciones — diseño aprobado y publicado

- Ajuste visual07/12: funcionalidad aprobada; distribución compacta implementada y **aprobada por el usuario el 07/12 tras revisar las capturas**. Título2rem, enlace secundario de regreso, navegación de dos vistas, buscador con lupa y filtros contiguos, indicadores uniformes y pies de tarjetas alineados. No tocar la barra global. Evidencia nueva:24 combinaciones habituales/extremas en ambos motores y seis tamaños,400tarjetas más12comprobaciones de filtros/teclado/tacto y dos regresiones Inventario. Ver `ASSIGNMENT_ASSET_LIST.md`. Publicación de esta fase autorizada 07/12; fases nuevas requieren su propia autorización.

- La entrada muestra los definitivos sin exigir búsqueda. Consultar PostgreSQL por páginas, distinguir conteos previos a filtrar disponibilidad de las filas resultantes y conservar búsqueda, filtros, página y foco al regresar. La carga móvil al desplazarse tiene alternativa de botón y no roba el foco; la carga manual da acceso por teclado a las tarjetas añadidas.
- Reutilizar la tarjeta responsive de Inventario y el flujo de custodia. Ver `ASSIGNMENT_ASSET_LIST.md` para evidencia y capturas. Revisión visual aprobada y publicación autorizada por el usuario el 07/12 (commit/push a `main`); sin deploy manual ni cambios en Render, Neon, Cloudinary, Data Protection o credenciales.

## Edición contextual desde el expediente — local, sin publicar

- Mantener las ediciones de catálogo, los vínculos del activo, la ubicación física y los movimientos de custodia como operaciones diferenciadas. Advertir el alcance compartido del catálogo. No editar la sede de catálogo de una ubicación existente desde el editor contextual del activo; registrar traslado desde el selector de destino.
- En «Transferir a otra persona», excluir la custodia actual en ambos selectores y validar el cambio de persona bajo el bloqueo del servidor antes de cualquier modificación combinada. No registrar clasificación sin cambio. Conservar snapshots, historial, fotos y condiciones.
- Comparativas y verificación local: `ASSET_CONTEXT_EDITING.md`. No hacer commit ni push de esta fase ni de las tarjetas pendientes antes de revisar las capturas.

## Trabajo vigente — tarjetas responsive de Inventario, 04/12/2026

- Usuario aprobó implementar la corrección de tarjetas con cabecera foto/código/nombre/categoría, datos a ancho completo y pie con condición/disponibilidad/Ver expediente. Tarjeta entera operable, sin botones interactivos anidados, etiquetas compactas, datos largos legibles. Mantener tabla de escritorio, reglas de negocio, expediente e identidad CPR. **No staging/commit/push hasta revisar las nuevas capturas**; las autorizaciones de publicación anteriores no cubren esta fase.
- Únicamente cambios locales de UI/documentación. No nuevas migraciones ni cambios Neon/Cloudinary/DP/credenciales. Usar fixtures realistas y extremos locales, con/sin foto, Libre/Ocupado y condiciones diversas; Chromium y WebKit en las seis resoluciones. No afirmar prueba de iPhone físico a partir de emulación.

## Regla permanente — contención y solapamientos por elemento

- En **todos los módulos actuales y futuros**, verificar solo que la página no tiene overflow horizontal **no es suficiente**. Revisar individualmente **tarjetas, contenedores, textos, etiquetas de estado, selectores, botones, formularios, ventanas modales y tablas**, tanto sus límites exteriores como sus hijos internos.
- Medir desbordamiento (`scrollWidth/clientWidth`, rectángulos reales y límites del contenedor), **solapamientos entre texto/imagen/iconos/acciones** y **contenido recortado**. Inspeccionar capturas y uso real, además de las mediciones. Un ancestro que recorta contenido no convierte el resultado en correcto. Excluir de esas mediciones solo elementos deliberadamente invisibles/accesibles (`sr-only`) o casos documentados de desplazamiento nativo, no el texto visible que resulta incómodo de distribuir.
- **No utilizar `overflow:hidden`, `overflow:clip`, elipsis o límites de líneas para esconder un problema estructural de distribución.** Corregir Grid/Flex, tamaños intrínsecos, `min-width:0`, columnas `minmax(0,1fr)`, wrap y colocación de acciones. El recorte decorativo de imágenes/bordes y el scroll deliberado de un visor/tabla se justifican por su función, nunca como excusa para perder información.
- Probar longitudes realistas y extremas, nombres completos, palabras sin espacios, vacíos, estados y contenido dinámico. Las etiquetas deben medir lo que su contenido necesite y envolver cuando no quepan; no estirarlas como barras por herencia de Grid/Flex. Confirmar teclado/foco/tacto y que la corrección no deteriora otros breakpoints. Documentar evidencias y límites de navegador/hardware.

## Corrección confirmada de render WebKit26 — batch2

- LogiPhoneaportado mostró error applyingbatch2. Causa reproducida nativamente enWebKit26.0: Razor emitía `@oncancel:preventDefault` como atributo literal; setAttribute lanza InvalidCharacterError. Chrome/WebKit27aceptaban el nombre y ocultaban el defecto. No atribuir este error a VPN/proxy/cookies sin evidencia.
- No usar `@oncancel:preventDefault` en diálogos: conservar @oncancel válido y prevenir cierre nativo sincrónicamente mediante showEditor/cancelGuardBound; C# decide cierre/descarte. Se corrigió Categories yContextDirectoryEditor. Dos tests inspeccionan árbol compilado para nombres inválidos;119/0/10de129suite,sixsizesWK26,beforefallabatch2/afterpass,Escape/persistencia/foto/localcorrectos,reviewship.
- Transporte restaurado a negociación normal SignalR para **todos**; forzarLongPollingeniOSeraunahipótesis y se retiró. Comprobaciónsesión/BFCache permanece. Documento CATEGORY_SAFARI_RECOVERY.md distingue causa reproducida frente a hipótesis históricas y hardware no probado. Publicación autorizada;sinDB/credenciales/DP/Cloudinary/Renderconfig/migraciones.

## Histórico — mitigación de arranque y sesión

- Mantener el arranque único explícito `app-start.js`: sesión204antes de circuito,401/no-store para inválida/inactiva con retorno local al acceso; sesión perdida en pestaña restaurada informa sin borrar por sí sola campos pendientes. BFCache/pagehide/pageshow con generación y single-flight, nunca doble Blazor.start.
- iPhone/iPad usa transporte SignalRLongPollingHTTPS autenticado; Android/escritorio negociación habitual. No cambia roles, contraseñas, reglas de negocio, DB/DP/Cloudinary o límites/configuración Render. Detección de plataforma es de compatibilidad, nunca de autorización.
- Validación: WebKitperfil iPhone0WS/HTTPSreal, categoría/opcioneslocalesguardadas/reabiertas y foto/borrador/finalización;Android1WSnormal;seis tamaños;117/0/10suite y18dirigidas;reviewship. Usuario autorizó corregir/publicar. No afirmar causa física del WebSocket confirmada ni dar por resuelto el iPhone sin reintento de la versión nueva. MasterCATEGORY_SAFARI_RECOVERY.md.

## Incidente móvil aún abierto — nueva captura

- ChromeiPhone sigue con error global durante Cargando y ficha vacía tras af538d6. No corresponde al fallo JS controlado con21categorías ya cargadas: no dar por resuelto el sistema móvil ni repetir una hipótesis como causa confirmada.
- Diagnóstico de excepciones de circuito en memoria, acotado/15min, sin mensajes privados; endpoint `/_diagnostics/interactive` solo Administrador y errores del propio usuario. Capturar excepción real del siguiente intento antes de elegir otra corrección. No DB/DP/credenciales/configRender. Evidencia en CATEGORY_SAFARI_RECOVERY.md.

## Corrección vigente — inicialización de Categorías/Safari

- Usuario pidió corregir y subir a GitHub. Se reprodujo en Render con WebKit **mediante descarga de módulo bloqueada en el navegador**: importación JS sin capturar termina circuito y deja controles deshabilitados. El Safari físico sigue sin traza/log privado: **no afirmar causa exacta del incidente confirmada ni logs de Render inspeccionados**. Chrome/WebKit normales autenticados funcionaron en lectura.
- `Categories` debe capturar fallos de inicialización, conservar circuito/datos cargados y ofrecer reintento real/single-flight con URL nueva tras fallo de módulo; no habilitar escritura antes de datos+JS listos. Respetar carga asíncrona aunque primer render ocurra antes. Cancelar/disponer módulo al salir. Editor usa ElementReference para foco, sin otra importación de primer render.
- Evento4101 fase/tipo/stack para diagnóstico, sin secretos/mensajes privados. No esconder `blazor-error-ui`, no migrar ni modificar datos/credenciales/configuración para silenciarlo. Evidencia `CATEGORY_SAFARI_RECOVERY.md`:20checksChrome/WebKit,seis tamaños,suite112/0/10local,reviewship. No guardar cambios remotos durante reproducción; commit/push autorizados de esta corrección.

## Autorización vigente — publicar registro compacto, 03/12/2026

- El usuario revisó y **aprobó las tres comparativas**. Autoriza commit/push a `main` después de Build/Publish Release, Markdown y secretos. La prohibición local inferior es histórica y queda superada únicamente para esta publicación. No rediseñar otra vez ni añadir funcionalidades; conservar reglas permanentes responsive/usabilidad y todas las reglas de negocio.
- Acabado aprobado: principal violeta CPR en reposo/foco, oscuro solo hover con ratón/pressed (evitar hover retenido táctil); editables blancos, disabled lienzo/texto atenuado/borde discontinuo, readonly lienzo; cierre SVG existente con aria-label/title y target44×44; backdrop42% como expediente existente.18checks dirigidos en seis tamaños más estados de puntero/foco/descarte, revisor Impeccable delta ship. Evidencia `REGISTRATION_LAYOUT_REVIEW.md` y `registration-polish-*`.
- No nuevas migraciones, conexiones/escrituras Neon o Cloudinary, modificaciones de DP/credenciales ni configuración Render/Auto-Deploy. El push puede activar el Auto-Deploy existente; no hacer deploy manual ni certificar SHA Live por el push. Excluir `design_referencias/`, capturas, harnesses y artefactos privados del commit.

## Histórico — implementación del registro compacto local, 03/12/2026

- Usuario aprobó corregir UX/UI de Nuevo activo, rápido, edición y vista previa. **Sin staging/commit/push todavía**: revisar primero resultado visual. No migraciones nuevas ni cambios Neon/Cloudinary/DP/credenciales/reglas de negocio. Esta instrucción supera autorizaciones históricas de publicación del módulo anterior.
- Ventana de altura intrínseca según contenido, máximo de viewport; no volver a imponer736/850px ni pantalla completa a fichas cortas. Un cuerpo desplazable, cabecera/acciones accesibles; impedir scroll programático del diálogo exterior. Grid alineado al inicio y controles simples44px a escala normal; móvil una columna, grupos/RAM/discos claros.
- Automático sin input vacío: «Se generará al guardar»; manual editable y códigos existentes conservados. Asteriscos/aclaración accesible sin bloquear borrador incompleto. Pasos numerados y teclado; Siguiente primario morado a la derecha en1/2, Guardar borrador secundario, Finalizar registro solo al final del completo. Un cierre con protección de cambios pendientes/foco.
- Evidencia `REGISTRATION_LAYOUT_REVIEW.md`:112/0/10de122 suite local;122checksUI únicos(108matriz+14suplemento), seis tamaños, revisión visual/fresca/delta ship.15comprobaciones funcionalesdesktop/tablet/móvil; seis activos/fotos sintéticas locales, sin servicios remotos. Antes/después reales en `.impeccable/review/registration-*`, ignorados; no confundir con validación remota de asignaciones anterior.
- Alturas desktop1440×900: categoría110→44px, Identificación736→451px,3características736→406px,Control736→672px. Características0/1/3/10/20:286/318/406/670/868px; solo20necesita un cuerpo desplazable. No declarar validación por detector/overflow solos; mantener revisión de foco/errores/contraste/legibilidad y estados largos.

## Estado vigente — asignaciones contextuales validadas, 03/12/2026

- La autorización posterior cubre exclusivamente `20261201210110_ContextualAssignments` en Neon `test-migracion-inicial` / `br-flat-smoke-b4kdmosq`, suite completa, recorridos reales y commit/push a `main` después de las comprobaciones. **Migración ya aplicada** en `ep-raspy-dream-b476uukh`, `neondb`, VerifyFull; 8 Inventory + 1 Identity + 1 DP, cero pendientes. No repetirla ni modificar migraciones aplicadas. Las prohibiciones locales siguientes son históricas y no prevalecen sobre esta autorización.
- Suite real **122 aprobadas / 0 fallidas / 0 omitidas**. Navegador HTTPS7485 con Neon/Cloudinary reales: **102 comprobaciones estado/viewport** (60 recorridos + 36 suplementarias + 6 delta), seis tamaños, sin violaciones Axe detectadas, overflow ni errores de página. Impeccable fresco/delta: ship; foco al cancelar/reutilizar, error resuelto y nombres completos corregidos. Detalle y límites en `CONTEXTUAL_ASSIGNMENTS.md`.
- Conservación final: 44 tablas anteriores, filas originales intactas y contadores solo crecientes; Identity/DP/historiales previos exactos. 83→92 activos, 38→47 fotos; nueve altas/nueve fotos ficticias (cinco UI, cuatro de dos ejecuciones de suite). La suite se repitió justificadamente tras corregir el snapshot del área elegida en una confirmación conjunta;122/0/0 final y regresiones de área asignada/cambiada/retirada verificadas. Manifiesto externo exacto, sin limpieza. No modificar production, configuración Render/Auto-Deploy, credenciales ni Data Protection; no deploy manual. El push puede activar el Auto-Deploy existente.

### Regla de respaldo para el entorno ficticio (solo la base de pruebas)

- **Alcance desde el 10/12/2026:** vale únicamente para `test-migracion-inicial`. En la base real se respalda y se comprueba antes de toda migración; prevalece «Regla permanente — producción y datos reales».
- El usuario confirmó que **todos los datos actuales son ficticios**. Mientras el entorno siga siendo exclusivamente de pruebas, no exigir un respaldo completo ni ensayo de restauración antes de cada migración ordinaria. Mantener verificación de rama/endpoint/base/TLS, revisión de SQL, autorización, conservación y comprobación posterior. Los hashes de filas no son un respaldo restaurable.
- Esta excepción no se extiende a datos empresariales reales, production ni una futura operación destructiva de limpieza. Al comenzar a utilizar datos reales, revisar la política de respaldo/recuperación antes de cambios que los afecten. Conservar fixtures/fotos hasta autorización específica por IDs.

## Histórico — implementación contextual local

- Usuario aprobó creación/edición contextual de empresas/personas/áreas/departamentos/inspectores, sin abandonar la asignación. **Área de trabajador y departamento del área son opcionales**; no preguntar ni inventar genéricos. Personas activas/habilitadas pueden recibir sin organización. Completarla después no reescribe snapshots/custodias anteriores.
- Inspección formal **opcional** en asignar/transferir/devolver. Si se registra, persona real explícita+condiciones completas; no atribuir por defecto al custodio/Identity ni crear hechos/condiciones supuestas. Foto principal para nuevas altas intacta.
- Flujo Activo→Empresa→Responsable→Confirmar; misma empresa usuaria marcada por defecto solo si no existe diferente, sin escrituras al abrir. Confirmación conjunta transaccional/revisión/recibo/auditoría; fallo revierte clasificación y custodia. Altas de catálogo explícitas persisten aparte con aviso y selección automática. ClassifyAsync independiente conservado.
- `20261201210110_ContextualAssignments` ySQL revisado preparados **solo local**, sin Neon/production/credenciales/Render/DP/Cloudinary/commit/push/despliegue. No borrar datos históricos/fixtures remotos. HEADpublicado83a21d7 corresponde a la fase anterior; autorizaciones previas no cubren esta extensión.
- Evidencia en CONTEXTUAL_ASSIGNMENTS.md:112/0/10de122,8tests nuevos;72checksUI locales,6tamaños,Axe0/overflow0/errores0,fallo de auditoría real en harnesslocal y rollback/reintento sin duplicados;rolesSistemas/Consulta y subeditores padre probados. Comparación83a local:14→5clics,6→2campos,10→0selecciones,2→0cambiosdevista;tiemposdeguionlocal documentados,no tiempo humano ni benchmark remoto.
- Impeccable obligatorio,revisor fresco/delta ship; error operativo en pie/foco y nombres seleccionados completos ajustables en móvil. Mantener una sola ventana contextual con pila de borradores, foco/Guardar/Cancelar/aviso de descarte. No introducir formularios anidados masivos ni depender de configuración previa de toda la empresa.

## Regla permanente — validar como usuario, no solo como desarrollador

- Toda funcionalidad nueva o modificación de un flujo debe evaluarse también mediante **recorridos reales en el navegador** sobre la versión que se entregará, con datos apropiados y permisos autorizados. Build, tests, Axe y responsive son necesarios, pero no sustituyen usar el formulario y comprobar su persistencia/recuperación.
- Priorizar menos campos manuales, clics y desplazamiento; nombres comprensibles para personas sin conocimientos técnicos; identificadores internos automáticos y estables; validaciones junto al control; edición contextual con foco/Guardar/Cancelar; estados de borrador/finalización y guardados explícitos. No pedir claves técnicas como tarea cotidiana ni simplificar borrando historia/controles de servidor.
- Utilizar **Impeccable obligatoriamente**, revisar escritorio y móvil, teclado/foco y errores/vacíos/cambios pendientes. Ejercitar el camino completo: crear, configurar, editar, guardar/recuperar y consultar; fotografía/finalización/custodia cuando correspondan. Registrar pasos/clics/campos/desplazamiento y comparar con el flujo anterior cuando sea una simplificación.
- Documentar qué se ejecutó realmente, evidencias/capturas, resultados y límites. Distinguir UI real sobre almacenamiento local de Neon/Cloudinary reales, emulación de dispositivo físico y datos ficticios de hechos empresariales. No declarar completado un flujo solo por la existencia de su botón o por pruebas que reflejen la implementación.
- Las escrituras de validación remotas, migraciones y publicación requieren su autorización propia. Reutilizar IDs/reintentos; conservar fixtures e imágenes hasta autorización específica de limpieza. Evitar repetir suites persistentes por rutina.

## Autorización posterior — validación real y publicación de UX01/12/2026

- Usuario autorizó exclusivamente20261201144321_SimplifiedInventoryExperience en test-migracion-inicial/br-flat-smoke-b4kdmosq. **Ya aplicada**, tras respaldo42tablas/1180filas/3secuencias y recuperación lógica local verificada. Endpoint ep-raspy-dream-b476uukh/VerifyFull; postflight44tablas/3triggers/0pendientes y filas anteriores intactas. No repetirla ni modificar production/migraciones previas.
- Suite Release real **114aprobadas/0fallidas/0omitidas**. Ocho códigosauto simultáneos en dos categorías, manual/auto colisión un dueño, reintentos idempotentes y rechazo sin foto comprobados. UI84checks=dosrecorridos×7estados×6tamaños, Axe0/overflow0/pageErrors0,42clics20entradas7selecciones0clavesmanuales por recorrido, renombrado conserva identidad. Informe SIMPLIFIED_UX_NEON_VALIDATION.md.
- Final:65→81activos,30→36fotos,13→19categorías;16activos ficticios nuevos (10borradores/6definitivos),6fotos authenticated/hash/versión/carpeta correctos. Filas originales44tablas conservadas; contadores solo crecientes; Identity/DP/historiales exactos. No limpiar fixtures, reservas o fotos. PrefijosUX3FACFC0 yVALIDA_UX_UI_9465708E y dos regresiones suite identificados.
- Commit/push a main autorizados **solo tras todas las comprobaciones**, sin deploy manual ni cambios Render/credenciales/DP. Compatibilidad Render: token antiforgery remoto descifrado con llavero existente/C+A/B, sin generación; contrato de configuraciónruntime no cambió ni exige variables nuevas. No se exportaron valores privados. Nueva autorización supera prohibiciones históricas de migrar/publicar siguientes; permanecen production/configuración/limpieza prohibidos.

## Trabajo vigente — simplificación UX local01/12/2026

- Usuario aprobó implementar todas las mejoras de USABILITY_REVIEW: nombres visibles sin claves; códigos de activo **automáticos por defecto y manuales** (ambos ya decididos, no preguntar otra vez); prefijo opcional por categoría y general; edición contextual/foco/confirmación; móvil directo; biblioteca distinguible/buscable; textos/errores/guardado claros. **No aplicar migraciones a Neon, production, commit/push/despliegue, limpieza ni cambios DP/credenciales.** La autorización GitHub anterior ya se ejecutó en c29a50a y no cubre esta fase.
- Implementación local en SIMPLIFIED_UX.md. Migración nueva20261201144321_SimplifiedInventoryExperience y SQL revisado preparados, **no aplicados remotamente**; no reescribir ninguna aplicada. PrefijoAssetCodePrefix+contadorUPSERT+reservas globales permanentes/triggers; noCOUNT+1, no reutilizar retirados. Códigos actuales/EQ_1 no se renumeran; manual alto eleva marca. Reservas se conservan incluso tras mantenimiento excepcional de un activo.
- Identificadores internos generados por servidor con locks/índices y reintentos idempotentes; edición no regenera claves. No fusionar biblioteca por nombre. FormSpecificationEditor pide nombre/tipo/opciones/unidad/obligatoriedad; Enterañadeopción; técnicosreadonlyavanzado. Diálogo contextual con preview/foco/cancelguard; móvilcatálogocolapsable. No autosave al explorar; guardado/finalización separados, foto obligatoria conservada.
- Verificación local104aprobadas/0fallidas/10remotas omitidas de114, siete tests nuevos de identificación/concurrencia/manualalto/retirados/upgrade/fotos. UI62checksestado/viewport, seis tamaños, Axe0/overflow0/pageErrors0; recorridoscompletos escritorio/móvilcon códigoauto/manual,cuatroactivosficticios/fotos procesadasenmemoria. NoNeon/Cloudinary realenesta fase. Comparaciónc29aislada:21→18clics,20→11entradas,9→0claves parael mismo recorrido. Capturas .impeccable/review/ux-*, evidenciaexternasimplified-ux-20261201.
- Impeccable revisor detectóP1Siguientepedíacódigoautomáticoantesdeasignar yP2CSStardíomanteníaquickcorto:corregidos,fullformavanzasin código/nombre sihaycategoría,alturaquick850medida yrevisordeltaship. Historial/bloques/grupos/empresas/custodias/expedienteamplio intactos, DataProtection sin cambios.

## Autorización de publicación GitHub — 01/12/2026

- Usuario autorizó commit y push de todos los cambios revisados de InventarioCPR a main, con migraciones, pruebas y Markdown, después de Build y revisión de secretos. Al consultar la condición Auto-Deploy respondió que se suba a GitHub directamente. Proceder al push autorizado; esto no certifica las variables privadas de Render ni autoriza cambiarlas o realizar un deploy manual.
- No modificar configuración Render, Neon, datos/fotos, credenciales ni funcionalidades. Excluir material ajeno design_referencias/ y artefactos privados. Las prohibiciones de commit/push de las fases siguientes son históricas; las demás restricciones se mantienen.

## Alcance vigente — preparación final de publicación30/11/2026

- El usuario aprobó la validación107/0/0 y pidió revisión final/publicación preparada, **sin commit/push/despliegue, cambios de production, borrado de fixtures/fotos ni nuevas funcionalidades**. No cambiar secretos/configuración remota sin autorización ni pedir contraseñas por chat. Las antiguas autorizaciones de publicación son históricas y no autorizan esta corrección.
- Auditoría actual READONLY20:44UTC: rama autorizada br-flat-smoke-b4kdmosq/ep-raspy-dream-b476uukh,42tablas/1145filas,64activos/30fotos,6Inventory+1Identity+1DPaplicadas, cero pendientes/modelChanges en tres contextos, triggers habilitados y baseline conservado. **No repetir migraciones aplicadas**.
- GitHubmain confirmado por git ls-remote=fb40096dcdbcffd5138527797f0df438850f3e96. Render público healthz204/acceso200/Blazor200/categorías302. Sin sesión/API Render ni loginAPIgh: deploymentLive/variables efectivas requieren dashboard. No inferir destino desde healthz ni afirmar SHA Live probado por CSS.
- Binariofb40096 ensayado en copia contra rama READONLY: lee expedientes básicos, pero interpreta bloques/grupos como escalares; **no es rollback operativo seguro ni debe escribir fichas nuevas**. Coordinar ventana sin escritores y corrección hacia adelante compatible, conservar esquema y DP; no Down/restauración antigua encima de escrituras nuevas.
- BuildRelease0errores/0advertencias, PublishRelease190archivos/bootBlazor/SkiaLinux sin archivos privados; NuGet sin vulnerabilidades conocidas. Suite107/0/0 yUI132checks/42funcionales se conservan; no repetir pruebas persistentes por rutina. No cambios funcionales en esta preparación.
- Neonexpuesta: titular confirmó resolución17/11; no marcar rotación pendiente automática ni repetirla sin evidencia nueva. C/A/B existen y están vigentes con privada; conservar, no regenerar. Variables Render solo se contrastan por diferencias; sin valores secretos.
- Inventario consolidado TEST_DATA_INVENTORY_20261130.md:59activos ficticios explícitos/5EQpor confirmar,6empresas ficticias,22personas con marcador/4dudosas,6categorías con marcador/5por confirmar o compartidas.30fotos verificadas,29ligadasapruebas/1aEQ-5;34reservas,4sinrecurso. Manifiestos privados externos. Limpieza solo preparada en TEST_DATA_RETIREMENT.md, con respaldo42tablas+bytes/ensayo/IDs/autorización separada. No borrar por prefijos/carpeta ni catálogos compartidos/Identity/DP/historial.
- Informe vigente ../RELEASE_READINESS.md y runbook ../DEPLOYMENT.md. Para activos reales faltan confirmación destino/configuración efectiva, autorización publicación y decisión sobre pruebas/catálogos/conciliación. No cargar empresas/personas/fechas supuestas. design_referencias/ es material ajeno, excluir del futuro stage sin eliminarlo.

## Trabajo vigente — fichas totalmente configurables, 2026-11-30

- El usuario aprobó corregir la implementación: **toda categoría nueva comienza vacía**, independientemente de nombre/Computer/General. Administrador y Sistemas eligen todos los campos específicos; Marca/Modelo/Serie son adaptadores seleccionables, igual que Procesador, RAM/módulos, Almacenamiento/discos y SO. Conservar almacenamiento técnico anterior, no duplicarlo en texto.
- Biblioteca reutilizable versionada y aplicación explícita por categoría. Grupos de un nivel, normales o repetibles, con identidad estable por fila. Duplicar una ficha copia configuración/validaciones/orden, no activos o valores. No preguntar de nuevo estas decisiones.
- Formulario compartido ConfiguredAssetFields para preview, rápido, completo y edición. Escrituras parciales verificadas en servidor; bloques ocultos/no tocados se restauran de persistencia, nunca se vacían por ausencia de controles. Nuevos requisitos sin bloqueo retroactivo. Historial especializado y filas retiradas conservados.
- Autorización posterior ejecutada: **20261130165025_ConfigurableCategoryForms ya aplicada exclusivamente en test-migracion-inicial, br-flat-smoke-b4kdmosq/ep-raspy-dream-b476uukh** tras respaldo de40tablas/866filas/3secuencias y recuperación lógica local. Postflight42tablas/4triggers nuevos/cero pendientes. No repetir, consolidar ni reescribir migraciones aplicadas. Backfill inicial explícito único, no regla de runtime.
- **No nuevas migraciones, production, commit/push/despliegue, limpieza ni cambios de credenciales/DP.** La autorización de publicación anterior es histórica; esta fase solo autorizó migración indicada y fixtures/pruebas remotas. Versión publicada fb40096.
- Validación real final **107 aprobadas/0 fallidas/0 omitidas**, UI132checks/42funcionales en seis tamaños, Axe0/overflow0/errores0; categoría vacía→tres campos→ocho tipos/bloques/grupos, biblioteca v2 soloA/Bv1, copia sin activos, guardado oculto, historia, reclasificación con IDcustodia exacto, transferir/devolver y compatibilidad anterior sin guardar. Filas previas de42tablas conservadas, Identity/DP intactos; activos61→64/fotos27→30. Prefijo VALIDA_FICHA_14B2A240 y dos regresiones persistentes; conservar fixtures. Informe/manifiesto en CONFIGURABLE_FORMS_NEON_VALIDATION.md. Suite local97/0/10 y78checks son evidencia histórica separada.
- Impeccable detector[], revisor ship; P2 de códigos largos invadiendo editor corregido/recapturado en6tamaños y aprobado por revisor delta. DESIGN solo prosa. PublishRelease/bootBlazor/EFmodelo correctos. HTTPS7467 y PG55441 detenidos. Sin certificación cámara física/Safari/nuevo Render.

## Autorización posterior: publicar categorías dinámicas

- Tras aprobar la validación real, el usuario pidió **«subilo»**. Se autoriza commit/push de los cambios revisados a main y comprobar el auto-deploy existente de Render. Esta instrucción supera únicamente las prohibiciones históricas de publicación que siguen debajo. No autoriza nuevas migraciones, cambios de variables/credenciales/production ni eliminar fixtures.

## Estado vigente: categorías dinámicas validadas con Neon real (2026-11-27)

- Usuario autorizó exclusivamente **20261127183955_DynamicAssetCategories** en test-migracion-inicial, br-flat-smoke-b4kdmosq. Se confirmó endpoint ep-raspy-dream-b476uukh/VerifyFull, respaldo de36tablas/574filas recuperado localmente, aplicación transaccional y postflight: cero pendientes/12triggers nuevos. No repetir la migración ni extender permiso a otra rama.
- Auditoría final conserva las filas previas de40tablas,55activos/21fotos originales, Identity/llavero/historial intactos. Estado actual61activos/27fotos: seis activos/seis fotos nuevos ficticios, cuatro categorías creadas completamente desde UI. Manifiesto exacto y límites en **DYNAMIC_CATEGORIES_NEON_VALIDATION.md**; prefijo VALIDA_CAT_32DA957C, más dos regresiones PRUEBA_/REG_SIMPLE_META_ identificadas por ID.
- Suite Release **99 aprobadas/0 fallidas/0 omitidas** con opt-ins autorizados. UI real desde HTTPS local, Neon/Cloudinary reales: **162 checks responsive**, Axe0/overflow0/pageErrors0,35comprobaciones funcionales, reclasificación preservando ID exacto de custodia/código/foto/empresa/ubicación, transferir/devolver y borradores anteriores sin guardar. DP descifrado en dos procesos, sin claves nuevas.
- Dos correcciones accesibles necesarias en TechnicalFormPreview: nombre de acción de foto coincide también durante carga y tarjetas móviles usan contenido nativo+prefijo sr-only, sin aria-label abreviado. Impeccable detector[], reviewer ship y fixes resueltos; DESIGN solo prosa. Helper opt-in de fotos revisa schema revision y admite carpeta de validación explícita; no omite requisitos.
- **Siguen prohibidos commit/push/despliegue, cambios de production/credenciales y eliminación de fixtures.** No se pidieron contraseñas ni modificó DP. La UI nueva se validó en localhost7461, no se publicó en Render. La autorización anterior de publicación no cubre este trabajo. Cualquier limpieza/reclasificación de activos anteriores requiere su propia autorización.

## Histórico: Build local de categorías dinámicas (2026-11-27)

- Usuario aprobó catálogo configurable, ocho tipos de características, límites y vista previa. La prohibición inicial de Neon se levantó únicamente para la validación descrita arriba; siguen prohibidos production, commit/push/despliegue y cambios DP.
- Administrador **y Sistemas** administran categorías/características; Consulta lee. Reutilizar actor Identity, revisiones y auditoría. El formulario común solo registra valores, nunca definiciones administrativas.
- Modelo relacional versionado: EquipmentCategory/CategoryAttributeDefinition y cuatro tablas generales, separadas de TechnicalConfiguration. UI/nuevas categorías por ID; diccionario de ocho claves solo para borradores anteriores. Nunca convertir claves desconocidas en Otros silenciosamente.
- Obligatorios nuevos sin bloqueo retroactivo de definitivos. Desactivar conserva valores; tipo/unidad estables, sin conversiones. Validar mínimo/máximo y longitud en servidor. Código/ID del activo se conservan y no se generan por categoría.
- Computer conserva ficha completa; General no muestra informática. No duplicar marca/modelo/serie ni técnica. Reclasificación separada con preview, motivo/historia/requisitos destino: mismo perfil y sin atributos técnicos antiguos sin mapeo. No cambia empresas, custodias o fotos.
- Migración **20261127183955_DynamicAssetCategories** aplicada posteriormente solo a la rama autorizada; SQL DynamicAssetCategories.review.sql conservado. No ejecutar en otro destino sin autorización. Uso en DYNAMIC_CATEGORIES.md, esquema DYNAMIC_CATEGORY_SCHEMA.md y evidencia real DYNAMIC_CATEGORIES_NEON_VALIDATION.md.
- Suite local Release: **89 aprobadas / 0 fallidas / 10 omitidas de 99**, diez casos nuevos. Navegador **60 checks (54+6)**, Axe0/overflow0/errores0, UI ocho tipos/preview/borrador/foto/finalización/recuperación, permisos y reclasificación end-to-end. Impeccable detector[], revisión independiente ship y delta aprobado; capturas ignoradas .impeccable/review/categories-*. No equivalen a servicios externos/cámara física.

## Preparación final de publicación — 2026-11-17

- Autorización posterior vigente: el usuario pidió «desplegar» y confirmó expresamente **Sí, commit y push** y **Sí, todo confirmado** para destino test-migracion-inicial, C+A/B y resolución de la credencial expuesta. Se permite publicar los archivos revisados y comprobar Render. Las prohibiciones de publicación siguientes describen la fase de preparación anterior; siguen prohibidos borrar fixtures, cambiar production o modificar secretos sin autorización específica. La configuración efectiva fue confirmada por el titular, no inspeccionada por el agente.
- Alcance vigente: auditoría y documentación; **no commit/push/despliegue, eliminación, cambio de variables/credenciales ni modificación de production**. No seguir modificando módulos ya validados sin una necesidad concreta. No iniciar muebles/electrodomésticos.
- La revisión READ ONLY confirmó 4 migraciones Inventory + 1 Identity + 1 Data Protection aplicadas en test-migracion-inicial, cero pendientes y cero cambios de modelo; filas previas de 36 tablas conservadas. No repetir migraciones para publicar contra esa rama. Otro destino necesita comprobación/autorización propia.
- Informe vigente: `../RELEASE_READINESS.md`; pasos exactos de Render y reversión en `../DEPLOYMENT.md`. C definitivo ya existe; conservar A/B históricos. Configuración efectiva de Render y rotación Neon expuesta siguen pendientes de intervención/autorización del titular; no mostrar secretos ni generar certificados por rutina.
- Nueve fixtures y ocho imágenes nuevos identificados en `TEST_DATA_RETIREMENT.md`; purga **solo preparada**, requiere respaldo actual, ensayo y autorización explícita de excepción a historia inmutable. No deshabilitar triggers, usar CASCADE ni borrar por prefijos como efecto de publicar.
- Hay 46 registros anteriores, **41 con marcadores de pruebas previas**; no llamarlos 46 activos empresariales confirmados ni incluirlos automáticamente en la purga de nueve. Hoja privada de 46 filas y flujo existente en `CONCILIATION_GUIDE.md`. No inventar custodios, propietarios o denominaciones fiscales.
- Última suite completa autorizada: 89/0/0. En esta preparación solo se ejecutó suite segura 54/0/35 y publish Release, sin crear fixtures; auditoría NuGet sin vulnerabilidades conocidas en ambos proyectos. Docker/Linux y comprobación autenticada del nuevo despliegue siguen pendientes.

## Empresas, custodias y disponibilidad

- La disponibilidad tiene **solo Libre y Ocupado**, derivada de la ausencia/existencia de custodia principal activa. No crear selector manual ni tercer estado; conciliación y condición técnica son dimensiones separadas.
- Indicadores Total/Libres/Ocupados cuentan solo definitivos, respetan ámbito de empresa/filtros y deben mantener Libres+Ocupados=Total, antes de paginar. La disponibilidad filtra filas después del desglose.
- Empresa propietaria, empresa usuaria, ubicación y responsable son independientes. El área ya no es independiente: es la del responsable mientras el activo está ocupado (ver «Área efectiva única»). No inferir ni cambiar las demás dimensiones a partir de otra. Catálogos dinámicos; no precargar CPRSA/DMA/MAA sin denominaciones confirmadas.
- Reutilizar StaffMember/Area/Department/Site/Location. Un trabajador no es una cuenta Identity; inspectores anteriores no se convierten en custodios automáticamente. Conservar IDs y snapshots históricos en los movimientos.
- Asignar/transferir/devolver requiere actor Identity autorizado, transacción, revisión/custodia esperada y recibo idempotente. Una transferencia cierra/abre atómicamente; no borrar auditoría ni modificar periodos cerrados.
- Conservar registro rápido/completo, fotografía obligatoria y expediente en ventana amplia; no introducir panel lateral permanente. Asignaciones se gestiona en flujo separado `/asignaciones`.
- Migración `20261116181150_CompaniesAndEquipmentCustodies` aplicada y validada con autorización el 2026-11-17 **solo en `test-migracion-inicial`** (`br-flat-smoke-b4kdmosq`, endpoint `ep-raspy-dream-b476uukh`). No repetirla ni ejecutarla en otra rama sin autorización. No hay autorización de commit/push/despliegue ni conciliación de activos anteriores. Procedimiento/evidencia en `ASSIGNMENTS.md` y `ASSIGNMENTS_NEON_VALIDATION.md`.
- Categorías generales/perfiles se implementan localmente: se pueden registrar muebles/electrodomésticos configurando el catálogo, no mediante formularios especializados programados por tipo. No renombrar tablas ni rehacer informática. No hay módulo de lotes/almacén.

## UI, UX y responsive

Estas reglas son obligatorias para cualquier trabajo que cree o modifique UI/UX, CSS, componentes Razor, diseño responsive o accesibilidad:

- Antes de comenzar el trabajo visual, cargar y consultar realmente la skill global `Impeccable` mediante la herramienta de skills. Mencionarla en la documentación o afirmar que se siguió sin haberla cargado no cumple esta regla.
- Aplicar durante el trabajo las instrucciones pertinentes de `Impeccable`. Mantener la skill como instalación global de OpenCode; no copiarla ni instalarla dentro del proyecto salvo que exista una necesidad técnica explícita.
- Antes de declarar terminado el trabajo, ejecutar las verificaciones pertinentes indicadas por `Impeccable`, validar visualmente el resultado e informar de forma concreta qué verificaciones se realizaron y cuál fue el resultado de cada una.
- Diseñar toda modificación visual de forma responsive para computadora, tablet y celular.

- Revisar `DESIGN.md` y la implementación existente antes de modificar Razor o CSS.
- Leer también `PRODUCT.md`, el brief de la superficie y los componentes/patrones compartidos; conservar la identidad actual y reutilizarlos. Cargar las instrucciones completas de la skill y las referencias aplicables, no solo su nombre. Hacer una revisión final y corregir los hallazgos relevantes antes de entregar.
- Adaptar estructura e interacciones por contexto; no limitarse a reducir una composición de escritorio.
- Validar como mínimo 360x800, 390x844, 768x1024, 1024x768, 1440x900 y 1920x1080.
- Comprobar teclado, foco, controles táctiles, formularios, estados, ausencia de scroll horizontal no previsto y capturas reales.
- En los seis tamaños revisar legibilidad, jerarquía, contraste, tamaños táctiles, solapamientos, nombres largos, diálogos, errores y estados vacío/carga/deshabilitado; medir overflow por sí solo no basta. Distinguir teclado virtual/hardware físico de emulación y registrar comprobaciones incompletas o límites.
- No modificar base de datos ni lógica empresarial solo para satisfacer requisitos visuales.

## Registro de equipos y fotografías

- RN-111/117: las altas nuevas son Borradores hasta tener mínimos válidos y una fotografía principal real confirmada. La autoridad es el servicio del servidor, no el botón de Razor.
- Reutilizar ID de borrador y reservas de subida en todos los reintentos. Los borradores se consultan aparte y no se incluyen en el conteo/listado normal de definitivos.
- Conservar equipos anteriores sin foto mediante la excepción legacy de la migración; no inventar evidencias ni fechas. No eliminar fotos ni periodos históricos, ni permitir democión de definitivos o retirada de la exigencia de foto.
- La migración `20261112200209_EquipmentDraftFinalization` se aplicó con autorización únicamente en `test-migracion-inicial` (`br-flat-smoke-b4kdmosq`). No repetirla en otra rama sin autorización. Las pruebas automatizadas ordinarias siguen usando bases aleatorias loopback; la validación remota controlada autorizada está en `MANDATORY_PHOTO_REAL_VALIDATION.md`.
- Data Protection ya validado se conserva. No mezclar su contexto, migración o certificados con esta funcionalidad. Mantener Identity y políticas vigentes.
- Estado y límites comprobados en `MANDATORY_PHOTO_REGISTRATION.md` y `MANDATORY_PHOTO_REAL_VALIDATION.md`; distinguir la fase simulada anterior del flujo real aprobado de Neon/Cloudinary. Chromium emulado o `setInputFiles` no certifican una cámara física. No hubo publicación por aplicar la migración.
