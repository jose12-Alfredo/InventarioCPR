# Rediseño del listado de Inventario — sistema C&P (15/12/2026)

Corrección posterior del arranque (una sola carga y controles listos, 18/12): `INVENTORY_STARTUP_FIX.md`.

Estado: **implementado en local, sin commit ni push, pendiente de la aprobación visual del usuario.** Sin Render, Neon, Cloudinary ni servicios remotos. Sin cambios de base de datos, migraciones ni reglas de negocio.

## Qué se pidió

Brief del usuario con maqueta para computadora, tablet y celular: aplicar el sistema C&P (`DESIGN.md`, `DESIGN_SYSTEM_REDESIGN.md`) al módulo Inventario. Un solo bloque de filtros con «Más filtros», accesos rápidos distinguibles de la navegación, tabla de diez columnas con la foto dentro de Activo, menú ⋮ para acciones secundarias, tablet y celular con composición propia y mobile first. Sin Exportar ni Notificaciones aunque aparezcan en la maqueta.

## Qué cambió

| Zona | Antes | Ahora |
|---|---|---|
| Encabezado | Encabezado propio de `Inventory.razor`, «Nuevo activo» | `PageHeader` del sistema, «Registro rápido» y **«Registrar equipo»**; insignia de datos ficticios si la base es de pruebas |
| Indicadores | Tres mosaicos Total/Libres/Ocupados | Cápsulas de filtro «Todos los equipos», «Libres», «Ocupados» (con cifra) y «Libres y funcionales»; enlace aparte «Gestionar asignaciones ›» |
| Filtros | Barra + `details` de filtros extra | Un bloque: buscador, Empresa propietaria, Categoría, Condición, «Más filtros» (contador real) → Empresa usuaria, Área, Responsable actual, Disponibilidad, Limpiar. Compacto: buscador + «Filtros» + «Limpiar» y panel con todos |
| Tabla | Nueve columnas con Foto separada; filas con foco | Diez columnas: Código, Activo (foto, nombre, marca · modelo), Empresa propietaria, Empresa usuaria, Categoría, Área, Responsable, Condición, Disponibilidad, Acciones (ojo + ⋮) |
| Tablet | Tarjetas en dos columnas | Tabla priorizada: categoría, área y responsable bajo el nombre; por debajo de 52rem el código sube sobre el nombre y Acciones queda en ⋮ |
| Celular | Tarjeta-botón | `InventoryAssetCard Detailed`: identidad, datos en dos columnas, pie con estados y «Ver expediente», menú ⋮ |
| Estados | Disponibilidad con colores CPR antiguos | Libre verde suave, Ocupado morado suave (`AssetAvailabilityBadge`, también en Asignaciones) |

Cambios de comportamiento deliberados:
- Las filas de la tabla ya no reciben foco. El teclado usa el botón del ojo (o el menú en tablet); la fila sigue abriendo el expediente con clic. Así no hay controles interactivos anidados en la fila.
- Las cápsulas rápidas no se desactivan durante la carga, para que no pierdan el foco. Solo se desactivan antes de que el circuito esté listo o si faltan estadísticas.
- El menú ⋮ ofrece «Ver expediente», «Gestionar asignación» (enlace a `asignaciones?equipo=…`) y «Editar expediente» si hay permiso de escritura. Este último reutiliza el editor existente.
- El título del formulario completo pasa a «Registrar equipo», igual que el botón.
- Los campos de filtro cerrados se retiran del DOM, nunca con `display:none`: así se evita el bloqueo de WebKit 26 con popovers dentro de ancestros ocultos (`LIBRARY_EXPORT_AND_WEBKIT_FIX.md`). Los menús de fila son popovers renderizados fuera de la tabla y de las tarjetas.
- El modo compacto lo decide un `ResizeObserver` con el ancho real del bloque de filtros (<56rem). Antes de que el JS informe, el primer pintado usa la distribución amplia y puede cambiar una vez en celular durante la carga.

Se conservan la búsqueda con retardo, todos los filtros y sus `@bind:after`, la paginación de PostgreSQL, los conteos sobre definitivos antes de paginar (Libres + Ocupados = Total), la vista de borradores, la conciliación pendiente, el expediente en ventana amplia, el registro rápido y completo, la foto obligatoria y el retorno del foco al cerrar el expediente.

## Archivos

- `Components/Pages/Inventory.razor`: solo página, título y componente. Se eliminó `Inventory.razor.css` (`.inventory-heading`) y las reglas `.inventory-heading` de `wwwroot/app.css`.
- `Components/Inventory/TechnicalFormPreview.razor`: marcado nuevo del listado; `PrimaryFilters`, `FilterToggle`, `ClearButton`, `MenuButton` y `Value`; `SetCompactFilters` (`[JSInvokable]`); `EditFromListAsync`; parámetro `TestEnvironment`; se retiraron `HandleRowKeyDownAsync` y `bindInventoryKeys`.
- `Components/Inventory/TechnicalFormPreview.razor.css`: se retiraron las reglas del listado anterior y se añadieron las `inv-*` con tokens `--ds-*` y consultas de contenedor `inv-workbench` / `inv-list`. Las reglas del expediente y del formulario no cambian.
- `Components/Inventory/TechnicalFormPreview.razor.js`: `observeFilters` / `unobserveFilters`; retorno del foco al control visible del mismo equipo (ojo, botón de tarjeta o menú).
- `Components/Inventory/InventoryAssetCard.razor(.css)`: parámetros `Detailed` y `Menu` y variante detallada. La variante de botón único de Asignaciones no cambia.
- `Components/Inventory/AssetAvailabilityBadge.razor.css`: colores del sistema.
- `Components/Shared/LucideIcons.cs`: añadidos `rotate-ccw`, `sliders-horizontal` y `arrow-up-down`.
- `wwwroot/css/design-system.css`: token `--ds-fs-dense` (13 px), documentado en `DESIGN.md` como «Tabla densa» y usado solo en las celdas de la tabla de diez columnas.
- `DESIGN.md`, `.opencode/MEMORY.md`, `AGENTS.md` y este documento.

## Verificación

Entorno: anfitrión local del scratchpad (`Program.cs` propio, puerto 7602) con la base desechable `inventariocpr_inventory_ui` en PostgreSQL local 127.0.0.1:55443. Datos **ficticios** sembrados por servicios reales (`InventoryService`, `EquipmentPhotoService`, `AssignmentService`):
- 38 definitivos (21 libres y 17 ocupados) y 4 borradores;
- nombres y responsables muy largos o sin espacios, y una empresa de 90 caracteres;
- equipos sin foto (el servidor responde 404 y se ve el icono de categoría);
- equipos sin empresa, sin área y sin responsable;
- condiciones Bueno, Regular, Malo, No funciona y Requiere revisión.

Las fotos son PNG sintéticos servidos en memoria. Ninguna conexión a Neon, Cloudinary ni Render.

| Comprobación | Resultado |
|---|---|
| Compilación Release | 0 errores, 0 advertencias |
| Suite de pruebas (Release, PostgreSQL local) | 191 correctas, 0 fallidas, 10 omitidas (remotas) de 201 |
| Recorrido `inv-flow.js` en Chromium, ocho anchos (320, 375, 390, 768, 1024, 1280, 1440, 1920) × diez estados | 80/80 sin incidencias ni errores de página |
| El mismo recorrido en WebKit (Playwright) | 80/80 sin incidencias ni errores de página |
| Axe (WCAG 2.1 AA + buenas prácticas), listado y filtros abiertos: Chromium 320/390/768/1440/1920, WebKit 320/375/768/1280/1440 | 0 violaciones |
| Detector Impeccable sobre los archivos modificados | 0 hallazgos en el código nuevo; 9 avisos en reglas anteriores del expediente y del formulario, sin tocar |
| Ajuste de texto en los filtros (placeholder y opción elegida frente al ancho útil, 1280/1440/1920) | todo cabe |

Cada estado mide, elemento por elemento, el ancho de página, los desbordes, los hijos que se salen de su contenedor, los solapamientos de texto y controles y los objetivos táctiles menores de 24 px. Los diez estados son:
- carga;
- filtros abiertos;
- filtros combinados (Empresa propietaria + Disponibilidad);
- filtros contraídos;
- cápsula «Libres y funcionales»;
- búsqueda sin resultados;
- menú ⋮ abierto;
- expediente;
- página 2;
- borradores.

Además, el recorrido comprueba:
- Libres + Ocupados = Total en las cápsulas.
- `aria-expanded` del botón y existencia de `#inventory-filters`.
- Contador real de filtros: 1 en «Más filtros» con un filtro en la segunda fila; 2 en «Filtros» en modo compacto.
- Los valores se conservan al contraer, sin cambios en el conteo; Limpiar retira el contador.
- `aria-pressed` de las cápsulas y el botón «Limpiar filtros» del vacío.
- El expediente se abre con teclado (Enter en el ojo o en el botón de la tarjeta; en tablet, desde el menú). Escape devuelve el foco a un control del mismo equipo.
- Paginación (página 2 y vuelta).

Revisión visual de capturas, sin fiarse solo del detector: 1440, 1280, 1024, 768 y 390 en carga; filtros combinados a 1440 y 390; menú en WebKit 1024; vacío a 768; borradores a 1920; expediente en WebKit 375. Ajustes que salieron de esa revisión:
- palabras normales cortadas a mitad;
- columna Activo demasiado estrecha;
- en tablet, el código pasa encima del nombre;
- buscador y botones en una sola fila;
- el ⋮ de la tarjeta sobresalía 6 px;
- «Más filtros» en dos filas por debajo de 80rem;
- opciones de los filtros recortadas.

Regresiones:
- **Asignaciones** (usa `InventoryAssetCard` y `AssetAvailabilityBadge`): la distribución no cambia; solo adopta los colores nuevos de la etiqueta.
- **Registro completo y rápido:** abren y cierran con Escape.

Incidencias anteriores, fuera de este cambio, comprobadas contra `HEAD`:
- A 320 px, la pestaña «Características» del registro completo desborda 92/88 px. Idéntico en `HEAD` (anfitrión aparte con el código confirmado).
- El asterisco de la leyenda de obligatorios se solapa con su texto.
- La lupa decorativa está dentro del buscador de Asignaciones, a propósito.

Capturas para revisión (ignoradas por git), en `.impeccable/review/`: `final-inventario-computadora.png` (1440×900), `final-inventario-tablet.png` (768×1024) y `final-inventario-celular.png` (390×844), a escala 2×.

## Límites

- Chromium y WebKit son de Playwright en Windows, emulando cada tamaño. No es un iPhone, un iPad ni un Android físicos, ni teclado virtual real.
- La sesión y los permisos son los del anfitrión local («Administración local»). No se validó con cuentas Identity reales ni con el rol Consulta en este rediseño; el menú oculta «Editar expediente» si `canWrite` es falso.
- El cambio de distribución al informar el `ResizeObserver` puede verse un instante durante la carga en celular.
- Asignaciones adopta los colores nuevos de la etiqueta de disponibilidad; su distribución propia no cambia (la migración del módulo es otra fase).

## Aprobación

- 15/12/2026: el usuario revisó las capturas y pidió «aber desplegalo». Commit y push a `main` autorizados. Sin migraciones; Render lo publica el usuario a mano.
