# Arranque de Inventario: una sola carga y controles listos (18/12/2026)

Estado: **en GitHub (`main`), con commit y push autorizados por el usuario el 18/12/2026 («Sí, subilo»).** Sin publicar en Render. Sin Render, Neon, Cloudinary ni servicios remotos. Sin cambios de base de datos, migraciones ni reglas de negocio.

## Qué informó el usuario

1. Al entrar a Inventario los botones aparecen desactivados y después los equipos «cargan dos veces» (captura con Registro rápido, Registrar equipo y los filtros en gris).
2. En otra computadora la página se colgó al tocar «Equipos de Computación» (una categoría principal) en el filtro.

## Causa del problema 1 (reproducida)

Inventario se dibuja dos veces: primero una vista previa rápida del servidor y luego la versión en vivo.
- La vista previa leía de la base de datos la página de equipos, las categorías, las empresas, las áreas, las personas y las condiciones.
- Mostraba todo eso con los controles desactivados.
- Luego la versión en vivo empezaba de cero: vaciaba la lista y volvía a leer todo.

Medición local con una demora de 150 ms por consulta para imitar una base remota:

| Momento | Antes |
|---|---|
| 0,05 s | Vista previa con 25 filas y los controles en gris |
| 0,3 s | La lista se vacía y los controles **se activan** |
| 2,8 s | Las 25 filas vuelven a aparecer |

Entre 0,3 y 2,8 s los filtros funcionaban con listas a medio cargar. En ese intervalo se perdió un toque en «Filtros» durante una prueba en WebKit 390.

## Corrección

`Components/Inventory/TechnicalFormPreview.razor`:
- La vista previa ya no consulta la base de datos (`RendererInfo.IsInteractive`). Muestra el marco de la página con el estado existente «Cargando equipos…».
- Los datos se leen **una sola vez**, en la versión en vivo.
- Los controles se activan solo cuando están las dos cosas: la conexión en vivo y los datos (`interactiveReady => circuitReady && startupLoaded`).

`Components/Inventory/TechnicalFormPreview.razor.css`:
- Hasta que el script mide el bloque y pasa a «Filtros» (el primer instante en celular y tablet), los campos se apilan.
- Antes se apretaban en columnas ilegibles: en celular «Categoría» se leía letra por letra.
- Este defecto ya existía y quedaba a la vista en el arranque.

Alternativa descartada: pasar los datos de la vista previa a la versión en vivo («persistent component state»). Se probó y el estado medía 57.944 caracteres con 25 filas y las listas, por encima del límite de 32 KB de los mensajes de SignalR. La conexión se cerraba con error en Chrome y WebKit. Con datos reales (más personas y empresas) sería peor. Se revirtió por completo.

Después de la corrección, con la misma demora:

| Momento | Ahora |
|---|---|
| 0,02–0,1 s | Marco de la página, «Cargando equipos…», controles en gris |
| 2,6–3,2 s | Las 25 filas aparecen **una vez** y los controles se activan en el mismo instante |

Los equipos tardan lo mismo en estar disponibles. Lo que desaparece es la lista que aparecía, se borraba y volvía a aparecer, y los controles activos sin datos.

## Problema 2: el cuelgue (no reproducido)

No se pudo repetir en local:
- Chrome y WebKit 26.
- 390, 1024, 1180, 1328 y 1440 px.
- Una categoría principal sin equipos, como la de la captura.
- Base de datos normal y lenta.
- Elegir la principal en cuanto el control se activa.
- Tres rondas de elegir, reabrir, expandir, contraer, volver a elegir, buscar y quitar el filtro.

**La causa no está confirmada.** La corrección del problema 1 cierra el intervalo en que el selector funcionaba con datos a medio cargar. No se afirma que esa fuera la causa. Si vuelve a pasar: anotar navegador y equipo, y consultar como Administrador `/_diagnostics/interactive` antes de 15 minutos (`CATEGORY_SAFARI_RECOVERY.md`).

## Verificación

Anfitrión local del scratchpad con Identity y la cuenta ficticia. PostgreSQL loopback 55443 en una base desechable. Demora simulada de 150 ms por consulta. Datos ficticios extremos (`CardFixtures`) más una principal vacía.

| Comprobación | Resultado |
|---|---|
| Build Release | 0 errores |
| Suite completa | 191 aprobadas / 0 fallidas / 10 omitidas (remotas), igual que antes |
| Arranque × 6 tamaños × Chromium y WebKit 26 (12 combinaciones) | 0 defectos en todas: «Cargando equipos…» en la vista previa, filas que aparecen 1 vez, controles nunca activos sin datos, sin campos apretados en el arranque, sin scroll horizontal, Axe 0, sin errores de página |
| Elegir una principal en cuanto se activa el control, con base lenta (Chrome y WebKit, 1328 y 390) | Sin cuelgue; filtro aplicado (0 equipos) |
| Recorrido repetido del selector (3 rondas × 8 pasos; Chrome y WebKit; 1328 y 390) | 96 comprobaciones sin cuelgue |
| Detector Impeccable sobre el CSS | Sin hallazgos nuevos; solo avisos anteriores de tamaños de letra |

Capturas (ignoradas por Git): `.impeccable/review/inventory-startup-loading-*` y `inventory-startup-loaded-*`, por motor y ancho.

## Límites

- Chromium y WebKit 26 de Playwright en Windows, emulando cada tamaño. No es un iPhone, un iPad ni un Android físicos.
- La demora simula una base remota. No se midió Render ni Neon reales.
- Durante la vista previa los contadores muestran «—» y la lista muestra «Cargando equipos…». Antes se mostraban datos que no se podían usar.
