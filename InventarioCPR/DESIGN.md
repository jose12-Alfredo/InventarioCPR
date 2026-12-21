---
name: InventarioCPR
description: Sistema de diseño C&P para operar el inventario de activos con claridad y precisión.
colors:
  primary: "#8642da"
  primary-hover: "#7030bf"
  primary-pressed: "#5e28a3"
  selected: "#f3ebfc"
  selected-border: "#dcc8f6"
  selected-hover: "#eadcfa"
  graphite: "#1b232a"
  graphite-raised: "#252f38"
  graphite-text: "#d0d5dd"
  graphite-muted: "#98a2b3"
  nav-disabled: "#8d97a5"
  canvas: "#f5f6f8"
  surface: "#ffffff"
  surface-subtle: "#f9fafb"
  ink: "#1b232a"
  text-secondary: "#667085"
  text-strong: "#475467"
  text-placeholder: "#6c7686"
  text-disabled: "#8a94a3"
  icon-disabled: "#a4acb9"
  border: "#e2e5ea"
  border-strong: "#c9ced6"
  danger: "#b42318"
  danger-ink: "#912018"
  danger-soft: "#fef3f2"
  danger-border: "#fecdca"
  success: "#067647"
  success-ink: "#05603a"
  success-dot: "#17b26a"
  success-soft: "#ecfdf3"
  success-border: "#abefc6"
  warning: "#93370d"
  warning-dot: "#f79009"
  warning-soft: "#fffaeb"
  warning-border: "#fedf89"
  info-soft: "#f2f4f7"
typography:
  page-title:
    fontFamily: "Inter, Segoe UI, system-ui, sans-serif"
    fontSize: "1.75rem"
    fontWeight: 700
    lineHeight: 1.2
    letterSpacing: "-0.02em"
  title:
    fontFamily: "Inter, Segoe UI, system-ui, sans-serif"
    fontSize: "1.5rem"
    fontWeight: 700
    lineHeight: 1.25
  section:
    fontFamily: "Inter, Segoe UI, system-ui, sans-serif"
    fontSize: "1.125rem"
    fontWeight: 650
    lineHeight: 1.3
  editor-title:
    fontFamily: "Inter, Segoe UI, system-ui, sans-serif"
    fontSize: "1.25rem"
    fontWeight: 700
    lineHeight: 1.3
  body:
    fontFamily: "Inter, Segoe UI, system-ui, sans-serif"
    fontSize: "0.9375rem"
    fontWeight: 400
    lineHeight: 1.5
  body-large:
    fontFamily: "Inter, Segoe UI, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.5
  label:
    fontFamily: "Inter, Segoe UI, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 600
    lineHeight: 1.4
  small:
    fontFamily: "Inter, Segoe UI, system-ui, sans-serif"
    fontSize: "0.75rem"
    fontWeight: 500
    lineHeight: 1.4
  table-dense:
    fontFamily: "Inter, Segoe UI, system-ui, sans-serif"
    fontSize: "0.8125rem"
    fontWeight: 400
    lineHeight: 1.4
  mono:
    fontFamily: "ui-monospace, Cascadia Mono, Consolas, monospace"
    fontSize: "0.875rem"
    fontWeight: 400
    lineHeight: 1.4
rounded:
  xs: "2px"
  sm: "6px"
  md: "8px"
  pill: "999px"
spacing:
  "1": "4px"
  "2": "8px"
  "3": "12px"
  "4": "16px"
  "5": "20px"
  "6": "24px"
  "8": "32px"
  "10": "40px"
  "12": "48px"
components:
  button-primary:
    backgroundColor: "{colors.primary}"
    textColor: "{colors.surface}"
    rounded: "{rounded.md}"
    padding: "0 16px"
    height: "40px"
  button-primary-hover:
    backgroundColor: "{colors.primary-hover}"
  card:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    rounded: "{rounded.md}"
    padding: "16px 24px"
  input:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    rounded: "{rounded.md}"
    padding: "0 12px"
    height: "44px"
  sidebar:
    backgroundColor: "{colors.graphite}"
    textColor: "{colors.graphite-text}"
    width: "232px"
---

# Design System: InventarioCPR

**Sistema de diseño C&P — vigente desde el 14/12/2026 (local, sin publicar).** El rediseño de Categorías y fichas fija el sistema que adoptarán los demás módulos: morado #8642DA, grafito #1B232A, Inter, iconos Lucide, radio de 8 px, controles de 40–44 px y espaciado en múltiplos de 4 px. Sustituye la paleta violeta #6D0DFF, el naranja de registro y Aptos. La fuente única de tokens y componentes es `wwwroot/css/design-system.css` (prefijo `--ds-` y clases `.ds-*`); los alias `--cpr-*` anteriores apuntan a los nuevos valores, de modo que Inicio, Inventario y Asignaciones ya toman la paleta y la tipografía, aunque su composición aún no se haya migrado. Evidencia y límites en `DESIGN_SYSTEM_REDESIGN.md`.

**Registro compacto aprobado03/12/2026:** altura intrínseca, campos simples44px, composición compartida entre completo/rápido/edición/preview.122checksUI(108+14),15comprobaciones funcionales agrupadas y suite local112/0/10; revisión Impeccable fresca/delta ship. Usuario aprobó comparativas y autorizó publicación tras Release/secretos. Acabado puntual validado con18checks adicionales: estados del principal, disabled/readonly, cierreicono44×44 y backdrop42% como expediente. Antes/después y límites en `REGISTRATION_LAYOUT_REVIEW.md`; ninguna migración nueva ni cambio de servicios remotos/DP/configuración Render.

**Estado vigente — Asignaciones contextuales, validacion real03/12/2026:** migracion `20261201210110_ContextualAssignments` aplicada solo en la rama autorizada de pruebas, suite122/0/0 y102 comprobaciones estado/viewport (60recorridos+36suplementarias+6delta) en seis tamaños sobre Neon/Cloudinary reales. Sin violaciones Axe detectadas/overflow/pageErrors; reglas automatizadas incompletas y limites documentados en CONTEXTUAL_ASSIGNMENTS.md. Revision Impeccable fresca/delta ship; foco restaurado al cancelar/reutilizar, error corregido desaparece y nombres completos de area/inspector/organizacion ajustan linea. Identidad/tokens intactos. Publicacion main autorizada tras verificaciones; no acredita SHA Live de Render.

**Evidencia historica — experiencia simplificada anterior,01/12/2026:** esa version se valido con Neon/Cloudinary reales: 84 comprobaciones de viewport/estado en seis tamaños, recorridos visibles de escritorio/movil con 42 clics, 20 entradas, 7 selecciones y 0 claves tecnicas, 114 pruebas aprobadas, renombrado con identidad estable y finalizacion con principal confirmada. Impeccable detector[] y revisor remoto ship, sin P0/P1. Capturas ux-neon-* ignoradas; `SIMPLIFIED_UX_NEON_VALIDATION.md`. La interfaz/tokens no cambiaron durante aquella validacion. Estos resultados no validan remotamente las asignaciones contextuales actuales; los anteriores 104/0/10 y 62 checks tambien son evidencia historica separada.

## Overview

**Creative North Star: «El panel de control C&P»**

Una herramienta de oficina sobria y precisa. El grafito estructura la navegación, el blanco y el gris claro sostienen el trabajo y el morado C&P marca únicamente lo que importa: la acción principal, la selección y el foco. Densidad moderada, jerarquía por escala y peso, y estados que se entienden sin depender del color.

**Key Characteristics:**
- Menú lateral grafito de 232 px en escritorio; encabezado blanco compacto de 64 px.
- Superficies blancas con borde de 1 px y sombra mínima sobre lienzo #F5F6F8.
- Morado para acción primaria, selección (#F3EBFC con texto #7030BF) y foco; nunca como relleno decorativo.
- Logotipo original de C&P con sus proporciones, sobre placa blanca en el menú grafito.
- Sin emojis, sin degradados y sin contenedores ni bordes redundantes.

## Colors

### Primary
- **Morado C&P (#8642DA):** botones primarios, elemento activo del menú, indicadores de selección y foco.
- **Morado hover (#7030BF) / pressed (#5E28A3):** estados de la acción primaria; #7030BF también es el texto sobre la selección.
- **Selección (#F3EBFC, borde #DCC8F6):** fila elegida del árbol, pestaña de módulo activa, selector abierto.

### Graphite
- **Grafito (#1B232A):** menú lateral, menú desplegable móvil y avatar. Texto #D0D5DD, secundario #98A2B3, hover #252F38.

### Neutral
- **Lienzo (#F5F6F8)**, **superficie (#FFFFFF)** y **superficie sutil (#F9FAFB)** para vacíos y zonas secundarias.
- **Texto (#1B232A)**, **secundario (#667085)** sobre blanco o lienzo, y **#475467** sobre fondos tintados, donde #667085 no alcanza 4,5:1.
- **Bordes (#E2E5EA)** y **borde fuerte (#C9CED6)** para hover de campos.

### Estados
- Peligro #B42318 (texto en avisos #912018), éxito #067647 (#05603A), advertencia #93370D con punto #F79009. Cada estado lleva texto o icono, no solo color.

**The Purple Is a Signal Rule.** El morado indica acción, selección o foco. Si aparece en otro lugar, sobra.

## Typography

**Fuente:** Inter variable (100–900), autoalojada en `wwwroot/fonts/inter-latin-wght-normal.woff2` con licencia OFL (`OFL-Inter.txt`), precargada y con Segoe UI/system-ui de respaldo. Inter es elección expresa del usuario para esta identidad.

### Hierarchy
- **Título de página** 28 px/700 (24 px en celular), interlineado 1.2.
- **Título del editor** 20 px/700; **sección** 18 px/650.
- **Cuerpo** 15 px/400, 1.5; **etiquetas y botones** 14 px/600; **metadatos** 12–14 px en gris secundario.
- **Tabla densa** 13 px/400, 1.4 (`--ds-fs-dense`): solo celdas de tablas de muchas columnas, como la de Inventario.
- **Monoespaciada** solo para códigos internos de solo lectura.

**The One Voice Rule.** Una sola familia; la jerarquía sale de tamaño, peso y espacio.

## Layout

- **Escritorio (≥64rem):** menú lateral grafito fijo de 232 px, encabezado de 64 px con migas de pan y menú de usuario, contenido con relleno de 24/32 px.
- **Tablet y celular (<64rem):** el menú lateral se sustituye por un botón de menú que abre un panel grafito desde la izquierda (`details` con `data-app-disclosure`, cierre por Escape, clic fuera o al navegar, bloqueo de desplazamiento). El encabezado muestra el logotipo; el nombre del usuario queda solo para lectores de pantalla y el menú de usuario agrupa Cambiar contraseña, Usuarios y Cerrar sesión.
- **Espaciado:** múltiplos de 4 px (`--ds-1` a `--ds-12`).
- **Contenedores:** los módulos usan consultas de contenedor (`container-type: inline-size`) para decidir su distribución por el ancho real disponible, no por el del navegador.
- El encabezado no usa `backdrop-filter`: crearía un bloque contenedor y el panel fijo del menú móvil quedaría limitado a la altura del encabezado.

**Listado de Inventario (rediseño C&P, 15/12/2026, local sin publicar).** Tres composiciones según el ancho real del listado (consulta de contenedor `inv-list`): **≥67rem** tabla de diez columnas en este orden: Código, Activo (foto o icono de categoría, nombre y marca · modelo), Empresa propietaria, Empresa usuaria, Categoría, Área, Responsable, Condición, Disponibilidad y Acciones (ojo para el expediente y menú ⋮). **40–67rem**, tabla priorizada: Categoría, área y responsable pasan bajo el nombre del activo. **Por debajo de 52rem**, además, el código sube encima del nombre y Acciones deja solo el menú, que incluye «Ver expediente». **<40rem**, tarjetas en una columna. Las celdas cortan líneas en los espacios; solo una palabra más larga que su celda se guiona o se parte. Sin elipsis, nowrap ni overflow oculto. Las etiquetas de estado nunca se guionan. Los menús de fila son popovers fuera de la tabla y de las tarjetas (regla de WebKit 26). Evidencia en `INVENTORY_REDESIGN.md`.

Los dialogos de registro rapido/completo y edicion usan altura intrinseca segun el contenido, limitada al viewport; cabecera y pie no encogen y solo el cuerpo desplaza (`REGISTRATION_LAYOUT_REVIEW.md`).

### Regla responsive e Impeccable

"Todo desarrollo o modificación visual de InventarioCPR debe diseñarse de forma responsive para computadora, tablet y celular. El agente debe consultar y aplicar la skill Impeccable disponible, ejecutar las verificaciones pertinentes y validar visualmente el resultado antes de declarar terminada la tarea".

- Toda entrega visual se revisa a 360x800, 390x844, 768x1024, 1024x768, 1440x900 y 1920x1080 (y 320 px cuando el componente lo admite), incluyendo carga, vacio, error, foco, teclado y controles principales.
- Validar individualmente tarjetas, contenedores, textos, etiquetas, selectores, botones, formularios, modales y tablas: limites exteriores/interiores, solapamientos y recortes. No esconder defectos de distribucion con overflow:hidden/clip o elipsis. La regla de AGENTS.md aplica a todos los modulos actuales y futuros.
- Las fotografias reales conservan su proporcion; la adaptacion visual nunca justifica modificar datos, persistencia o reglas empresariales.

## Elevation & Depth

Borde primero, sombra mínima. `--ds-shadow-sm` para tarjetas en reposo, `--ds-shadow-md` para elementos elevados, `--ds-shadow-lg` para menús y diálogos, `--ds-shadow-up` para la barra de guardado fija abajo. Velo de diálogos `--ds-scrim` (grafito al 48 %).

## Shapes

Radio de 8 px (`--ds-radius`) en controles, tarjetas, menús y diálogos; 6 px (`--ds-radius-sm`) en filas dentro de listas y elementos de menú; 999 px solo en etiquetas de estado y avatar; 2 px en el subrayado de pestañas.

## Components

### Inventario: encabezado, filtros y accesos rápidos
- Encabezado `PageHeader` «Inventario» con «Registro rápido» (secundario) y **«Registrar equipo»** (primario, sustituye a «Nuevo activo»). Debajo, la insignia «Datos ficticios · entorno de pruebas» cuando la base es de pruebas.
- **Un solo bloque de filtros.** Amplio: buscador, Empresa propietaria, Categoría, Condición y «Más filtros» en una fila; «Más filtros» despliega Empresa usuaria, Área, Responsable actual, Disponibilidad y Limpiar. Con el área de trabajo por debajo de 66rem el buscador ocupa su propia fila. Compacto (bloque <56rem, lo informa un `ResizeObserver`): buscador con «Filtros» y «Limpiar» en la misma fila mientras quepan, y un panel con todos los filtros. El botón muestra el número real de filtros activos (en amplio solo los de la segunda fila; en compacto todos) y los valores se conservan al contraer. Los campos cerrados se retiran del DOM, nunca con `display:none` (popover de `CategoryPicker` y WebKit 26).
- **Accesos rápidos:** cápsulas de filtro «Todos los equipos», «Libres», «Ocupados» (con su cifra, punto verde o morado) y «Libres y funcionales», con `aria-pressed`. Separado y sin borde, el enlace de navegación «Gestionar asignaciones ›». Las cifras salen de PostgreSQL sobre definitivos, según empresa y filtros, antes de paginar. Libres + Ocupados = Total. La conciliación pendiente se comunica en un aviso aparte.
- **Barra del listado:** pestañas Definitivos y Borradores, contador «Mostrando a–b de N equipos» (`role=status`) y «Ordenados por código». Vacío con «Limpiar filtros» cuando hay criterios; error con «Reintentar».
- **Disponibilidad:** solo Libre (verde suave) u Ocupado (morado suave), separada de la condición.

### Modulo Asignaciones
- Refinamiento07/12: título operativo2rem como Inventario; sin introducción que retrase los activos. Regreso secundario junto al título, navegación de dos vistas con selección subrayada y44px táctiles. Buscador con lupa toma el ancho disponible y comparte fila con Filtros; opciones desplegadas en flujo normal. Total/Libres/Ocupados de tamaño uniforme. Solo en Asignaciones, tarjetas con relleno reducido y centro flexible para alinear pies por fila; nombres completos. Tabla con más ancho para identidad. La barra global queda fuera de esta fase. Evidencia y capturas habituales/extremas: `ASSIGNMENT_ASSET_LIST.md`.
- La entrada muestra activos definitivos con tabla compacta o tarjetas compartidas de Inventario, según el ancho del contenedor. Búsqueda visible, filtros secundarios desplegables, tres indicadores compactos y acciones Asignar activo/Gestionar asignación. Carga progresiva en tarjeta y botón accesible; restauración de foco tras gestionar el activo. Capturas en `ASSIGNMENT_ASSET_LIST.md`.
- El expediente amplio presenta «Asignación actual» con acciones discretas junto a cada dato, etiquetas de disponibilidad compactas y valores largos con ajuste de línea. La edición contextual conserva el expediente abierto; los diálogos nativos tienen cuerpo desplazable, pie accesible y advertencia si guardan en catálogo compartido. Transferir y devolver son acciones aparte. Evidencia en `ASSET_CONTEXT_EDITING.md`.
- Ruta `/asignaciones`, con acceso al equipo desde `/asignaciones?equipo={id}` dentro del expediente amplio existente.
- El camino principal es **Activo seleccionado → Empresa → Responsable → Confirmar asignacion**. Solo admite activos definitivos; los borradores se finalizan en Inventario con su fotografia. Un activo libre abre el formulario de asignacion; uno ocupado muestra Transferir a otra persona y Liberar / registrar devolución. El resumen conserva identidad, responsable, empresa y disponibilidad; datos actuales, informacion adicional, otras operaciones e historial se consultan mediante `details`.
- Tres pestañas con selección visible mediante `aria-pressed`: **Activos**, **Personas** y **Empresas y áreas**. La dirección decide cuál se ve (`?vista=personas`, `?persona=ID`, `?vista=empresas`), de modo que recargar, «Atrás» o compartir llevan al mismo lugar.
- **Personas** (21/12): buscador sin tildes ni orden de palabras, cápsulas Todas / Con activos / Inactivas con activos y filas con área, código y cantidad de activos. Desde 60rem de contenedor, lista de 19rem y persona al lado; por debajo, una u otra a pantalla completa con «Volver a personas». Consultar es lo primero; «Nueva persona» y «Editar datos» son acciones aparte y abren el editor contextual existente. Decir siempre «activos», nunca identificadores internos salvo homónimos sin otro dato que los distinga.
- Volver al inventario conserva el acceso publico al listado. Los catalogos generales mantienen lista/editor en dos columnas y se apilan bajo 48rem. Las altas necesarias para asignar se resuelven en contexto, sin cambiar de vista ni agregar un lateral permanente al inventario. El expediente conserva su ventana amplia y su navegacion existente.
- Empresa propietaria y empresa usuaria siguen siendo dimensiones independientes. La casilla La empresa usuaria es la misma que la propietaria se inicia marcada solo cuando no hay una usuaria distinta ya registrada: si falta usuaria o coincide con la propietaria. Desmarcarla muestra el segundo selector. Abrir el activo o el formulario no escribe ni normaliza esos datos; la eleccion se aplica unicamente al confirmar.
- El area administrativa del activo, el area de la persona y el departamento son **opcionales**. Un responsable nuevo puede crearse solo con su nombre, activo y habilitado para recibir activos por defecto desde Crear responsable, y ser elegible sin area, departamento ni estructura organizacional. No se crean organizaciones genericas ni se exige que el area del activo coincida con la de la persona. Una persona no necesita cuenta Identity; el codigo de personal es opcional y los identificadores internos no son una tarea cotidiana.
- Crear/Editar empresa propietaria, empresa usuaria, responsable, area o persona que inspecciono abre `ContextDirectoryEditor`: un unico `dialog` nativo compacto, de hasta 36rem, con foco inicial, foco visible, restauracion al cerrar y acciones Guardar/Cancelar. El cuerpo se desplaza mientras cabecera y pie permanecen accesibles; en celular conserva margenes compactos y acciones de ancho compartido. Los cambios pendientes requieren confirmacion antes de descartarse.
- Crear/Editar area desde una persona, o departamento desde un area, reutiliza **ese mismo dialogo** con una pila de borradores. Guardar selecciona la entidad padre y vuelve al editor anterior conservando lo escrito; Volver sin guardar descarta solo el nivel actual tras confirmar cuando corresponde. No se apilan ventanas modales ni se pierde el borrador de la asignacion. La comprobacion de nombres similares permite Usar existente y exige confirmar homonimos de personas/areas cuando corresponde, sin fusionar identidades por nombre.
- El editor avisa explicitamente: Se guarda en el catálogo aunque después cancele la asignación. Guardar una entidad es una persistencia propia y explicita: la nueva entrada queda seleccionada al regresar, con aviso de que el catalogo esta guardado y la asignacion aun no esta confirmada. Cancelar la asignacion no deshace esas altas; abrir o explorar el editor no guarda automaticamente.
- La confirmacion principal guarda **clasificacion y custodia atomicamente**, con revision/custodia esperada, solicitud idempotente y auditoria: si falla, no se guarda ninguna parte de esa asignacion. Las altas de catalogo explicitamente guardadas conservan su persistencia independiente. Cambiar solo empresa o área sigue disponible en Otras operaciones como guardado independiente que conserva la custodia. Transferir cierra y abre custodias atomicamente; devolver conserva empresas e historial. Libre/Ocupado sigue derivado de la custodia, no de un selector manual ni de una inspeccion supuesta.
- Registrar una inspección en este movimiento es una opcion explicita en asignacion, transferencia o devolucion. Al activarla se elige la persona que realmente comprobo y se registran las condiciones fisicas/operativas observadas de entrega y/o recepcion segun el movimiento. No se preselecciona al responsable ni a la cuenta conectada como inspector; la misma persona puede elegirse si realmente inspecciono. Sin inspeccion no se inventan hechos ni se cambian condiciones anteriores. La conciliacion tampoco inventa fechas antiguas: una fecha original solo se registra cuando se declara conocida.
- El pie de confirmacion es sticky, tambien en movil, respeta el area segura y mantiene Cancelar/Confirmar y el resultado de la accion accesibles. Los errores de campo aparecen junto al control; los errores globales de una operacion aparecen junto a sus acciones, y los de carga/seleccion en el contexto correspondiente. Los fallos de envio llevan el foco al error de campo o global sin borrar el formulario; exitos usan `role="status"` y errores `role="alert"`. Los nombres seleccionados se repiten completos bajo los selectores con ajuste de linea; titulos, acciones y campos pueden envolver sin desbordamiento horizontal. A 40rem o menos las vistas y campos se apilan en una columna.

### Modulo Mantenimiento (local, 18/12/2026)
- Estilos en `wwwroot/css/maintenance.css`, prefijo `mnt-`, sobre los componentes `ds-*`. Cinco vistas con `ds-tabs--module`; cuando el contenido mide menos de 56rem muestran nombres cortos (Resumen, Mensual, Anual, Historial, Ajustes) y bajo 30rem icono sobre texto. Nada se esconde fuera del borde: las pestañas internas pasan a otra línea.
- Listas con tres niveles por ancho del contenedor: tabla completa (≥ 90rem), tabla sin columnas secundarias con categoría y tipo bajo el nombre (62–90rem), tabla priorizada (40–62rem) y tarjetas (< 40rem). Códigos, fechas y estados no se cortan; solo el nombre del activo corta palabras sin espacios. Menús ⋮ fuera de la tabla y de las tarjetas.
- Estados con icono + texto: Pendiente (neutro, reloj), En proceso (morado, llave), Completado (verde, círculo con check), Vencido (rojo, triángulo), Cancelado (neutro, ×). «En proceso · fuera de fecha» (ámbar) es una advertencia, no un estado guardado; los correctivos no la muestran.
- Preventivos proyectados (`mnt-mark--projected`): borde y círculo punteados, texto secundario, sin relleno; nunca el aspecto de un estado real. Calendario anual por activo en tabla desde 60rem y en tarjetas por debajo, con leyenda siempre visible y la aclaración de que no son órdenes.
- Trabajo repetido (`mnt-repeated`): alerta ámbar junto a la barra de guardado, con enlaces a los existentes en otra pestaña y casilla de confirmación; el error enfoca la casilla.
- Gráficos de una sola serie morada con pista gris para programados, un solo eje con valores redondos, valor al enfocar o pasar el puntero y «Ver datos en tabla». En gráficos estrechos los meses se muestran con su inicial.
- Detalle del mantenimiento: formulario a la izquierda y ficha del activo y fechas a la derecha (≥ 75rem, fija al desplazar); en celular la ficha va primero. Barra de guardado con estado «Cambios sin guardar». Gastos en dos líneas por fila bajo 30rem.
- Fechas: DD/MM/AAAA con barra fija en todo el módulo. Bajo cada selector de fecha nativo, `MaintenanceDateEcho` muestra la fecha elegida escrita («martes 15 de junio de 2027 · 15/06/2027», icono de calendario, texto secundario y la fecha numérica en negrita sin partir), unida al campo con `aria-describedby` y `aria-live="polite"`.
- Programar mantenimiento: antes de confirmar, los bloqueos van en alerta roja («No se puede programar: …») y deshabilitan el botón; las advertencias en una alerta ámbar con lista; debajo, «Mantenimientos abiertos de este activo» con referencia, tipo, fecha y estado (el estado baja de línea en ventanas estrechas mediante consulta de contenedor).
- Indicadores (21/12/2026): los del mes y los acumulados van en bloques con título propio; el acumulado lleva fondo atenuado (`mnt-ind`) y sus celdas son botones que abren la lista. Nunca una cifra de ámbito mixto ni sin título. Mientras se actualizan se atenúan con `aria-busy`.
- Celular (contenedor < 40rem, medido con `ResizeObserver`): cabecera con las dos acciones principales a la par y el resto en ⋮; búsqueda y «Filtros (n)»; cuatro indicadores y «Ver todos»; selector nativo para las listas; año como doce filas desplegables con conmutador a «Vista detallada». Los textos cortos de botón («Programar», «Registrar») conservan el nombre completo accesible.
- «Contexto en la fecha del trabajo»: tarjeta aparte de la ficha actual del activo (cuyas etiquetas dicen «actual»), con la fuente como insignia con icono: Registros del sistema (verde), Información insuficiente (ámbar), Completado manualmente (morado, lápiz), Datos actuales (neutro). «Sin información histórica» se escribe en el valor; nunca se deja vacío ni se rellena con datos de hoy.

### Acceso y cuentas
- Acceso, Cambiar contraseña, Administración de usuarios y avisos se generan en `AccountPages.cs`: paginas completas del servidor que funcionan sin JavaScript, con controles de 44 px o mas; aún usan su propia hoja con la paleta y Aptos anteriores y quedan pendientes de migrar al sistema C&P. No añadir estilos por pantalla.
- Cada resultado tiene una pagina que explica que hacer: sin permiso, contraseña cambiada, demasiados intentos. Nunca una respuesta vacia.
- El mensaje de error va arriba del formulario y el campo equivocado recibe el foco; lo escrito se conserva, salvo las contraseñas. Los nombres y correos largos envuelven completos.
- La identidad del entorno se muestra en la navegacion: «Inventario operativo · Información real» o el aviso de pruebas. No debe ocultarse.

### Catalogo de categorias
- Corrección local14/12 de WebKit26: el panel nativo `cat-tree-menu` vive fuera del árbol que se colapsa al elegir en móvil. Conserva anclaje, botón y acciones; no debe volver a colocarse como descendiente del contenedor que pasa a display:none. Diagnóstico antes/después en `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`.
- Compatibilidad de diálogos: Escape cancela el cierre nativo inmediatamente en JS y C# decide el descarte después. No usar modificadores Razor que el compilador emita como atributos literales; `@oncancel:preventDefault` producía InvalidCharacterError y fallo batch2 en WebKit26. No requiere rediseñar ni esconder el aviso global. Regresión/capturas en CATEGORY_SAFARI_RECOVERY.md.
- Carga de administrador con estado explicito; si falla datos/interaccion, alerta local y Reintentar carga con boton secundario existente. Mantener controles dependientes deshabilitados hasta estar realmente listo y habilitarlos despues de recuperacion comprobada. No ocultar el error global de Blazor ni afirmar que un error de circuito es de Safari por su nombre. No cambiar la identidad visual para un fallo de red; evidencia y limites en CATEGORY_SAFARI_RECOVERY.md.
- Subcategorias: cada principal se expande con un boton propio de 44 px unido a la tarjeta (flecha que gira 90 grados, 160 ms, respeta movimiento reducido). Empiezan contraidas; la busqueda abre las coincidencias y el grupo seleccionado queda abierto. La lista las muestra con sangria bajo su categoria principal y el texto de ubicacion usa «Principal › Subcategoria» en tabla, tarjetas y expediente. Inventario, Asignaciones y el registro usan un mismo selector jerarquico (`CategoryPicker`): boton de 44 px con la ruta elegida y panel nativo con busqueda, principales contraidas y flecha para abrirlas (en celular, panel inferior con titulo y cierre). Si al abrirse el panel no cabe en la pantalla, su altura se limita al espacio disponible y la lista se desplaza dentro. Los filtros ofrecen «Todo en Principal»; el registro solo categorias finales activas y nunca elige solo. La reclasificacion conserva `optgroup` nativo. En escritorio el catalogo se desplaza de forma independiente junto al editor.
- Ruta `/categorias`, titulada Categorías y fichas (`PageHeader`), con pestañas de módulo Categorías y Biblioteca reutilizable. La escritura del catalogo corresponde a Administrador y Sistemas; los controles de escritura quedan deshabilitados sin permiso y la vista lo explica.
- **Distribución (contenedor ≥56rem):** árbol de 18rem y editor. El árbol es una tarjeta fija al desplazar con «Categorías (N)», menú ⋮ (Nueva subcategoría, Expandir todas, Contraer todas), buscador, «Nueva categoría» y filas de 44 px: flecha solo en principales con subcategorías, icono, nombre completo, número de activos definitivos (conteos completos para lectores de pantalla) y «Inactiva» cuando corresponde. La fila elegida usa fondo de selección y texto morado; la lista se desplaza sola para mostrarla (`reveal` en `form-ux.js`).
- **Tablet y celular (contenedor <56rem):** un selector jerárquico de 56 px con icono, nombre y tipo/conteos abre y cierra el mismo árbol; junto a él, «Nueva categoría». Elegir una categoría cierra el árbol. En celular la cabecera del editor solo muestra el nombre y el menú ⋮, porque el selector ya muestra la ruta.
- **Editor:** cabecera con icono, nombre, tipo (Categoría, Subcategoría de X, Categoría principal · N subcategorías) y menú ⋮ con Duplicar ficha e Historial de configuración, cada uno en su diálogo. Pestañas Datos, Características, Subcategorías (solo principales) y Vista previa.
- **Mover una categoría siempre se confirma.** Cambiar «Pertenece a» y Guardar, o «Mover categoría existente» › «Revisar y mover», abre un diálogo con ubicación actual y nueva y lo que ocurre: activos, borradores, códigos, fotos e historial no cambian; la ficha se conserva; Inventario y Asignaciones mostrarán la ruta nueva; la principal de destino deja de recibir activos propios si aún no agrupaba; la principal anterior vuelve a ser normal si se queda sin subcategorías; y, si hubo otros cambios en Datos, que también se guardan. Cancelar no guarda nada.
- Toda categoria nueva comienza con cero campos especificos, cualquiera sea su nombre o perfil historico. Datos prioriza nombre visible y descripcion opcional; Configuración avanzada reune el prefijo opcional para codigos de activos, icono, activacion y codigo interno generado de solo lectura. Cambiar el prefijo no renumera activos existentes; el nombre y el perfil no agregan Marca, Modelo, Serie ni bloques informaticos.
- Datos agrupa nombre, «Pertenece a» y descripción; «Configuración avanzada» (`ds-disclosure`) reúne prefijo, icono, activación y código interno. Características y Vista previa se habilitan tras guardar. La barra inferior muestra «Cambios sin guardar», Cancelar (descarta y recarga lo guardado) y Guardar cambios. Características distingue con etiquetas «Propia» y «Biblioteca» (con icono) cada elemento; no existe herencia entre principal y subcategoría, por eso no hay etiqueta «Heredada».
- Caracteristicas prioriza nombres comprensibles, tipo, obligatoriedad y estado; permite crear caracteristicas o grupos, agregar desde biblioteca y reordenar con Subir/Bajar. Editar un elemento abre el dialogo contextual con vista previa en vivo, foco inicial, restauracion del foco al cerrar y confirmacion antes de descartar cambios. Las acciones incluyen el nombre del elemento. La ficha vacia explica que solo se agregan las caracteristicas necesarias.
- Duplicar ficha (menú ⋮) abre un diálogo que explica qué se copia y qué no, pide el nombre nuevo y copia campos, bloques, grupos y validaciones, sin activos ni valores. Historial de configuración muestra fecha UTC, persona y la acción en lenguaje claro (Datos de la categoría guardados, Característica guardada, Orden de características cambiado, Característica agregada o actualizada, Ficha duplicada, Características importadas de otra categoría). Los mensajes de resultado usan `role="status"` y los errores, `role="alert"`.

### Biblioteca reutilizable y editor de especificaciones
- Extensión local14/12: acción contextual «Guardar en biblioteca» por característica; «Seleccionar para biblioteca» habilita casillas, seleccionar todas y revisión de un lote. Diálogo `LibraryExportDialog` con disponibles/equivalentes/conflictos, detalle de configuración de solo lectura, origen/no valores explícitos y confirmación del número elegido. Cabecera/pie estables y un cuerpo desplazable, sin scroll exterior; móvil apila estados y acciones. Error junto al pie con foco y Revisar de nuevo; Cancelar/Escape vuelve al botón explícito (también tras toque WebKit) y éxito enfoca el resultado. Usa tokens/componentes C&P existentes, sin estilos globales nuevos. Capturas/evidencia en `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`.
- Una sola biblioteca versionada reune caracteristicas simples, adaptadores de Marca/Modelo/Número de serie, bloques de Procesador, Memoria RAM y módulos, Almacenamiento y discos, Sistema operativo y grupos. Las entradas priorizan nombre y descripcion de tipo de dato, unidad, opciones y usos; busqueda y filtro por tipo ayudan a elegir. Codigo y version son informacion tecnica secundaria desplegable; la lista compacta permanece alineada al inicio junto al formulario de edicion.
- La lista usa columnas de rejilla y tarjetas que pueden contraerse; los codigos estables largos se parten dentro de cada tarjeta para evitar invadir la columna del editor en escritorio y conservar el contenido dentro de la lista apilada en tablet y celular. Agregar desde biblioteca no fusiona elementos por coincidencia de nombres.
- Crear en biblioteca y Guardar versión en biblioteca usan el mismo editor de especificaciones que la categoria. Guardar una version no actualiza categorias automaticamente: Revisar y agregar o Revisar versión abre la especificacion para revisarla y Guardar elemento en categoría aplica explicitamente la version a esa ficha.
- El editor usa etiquetas asociadas, inputs, selects, textarea y checkboxes nativos. Los identificadores internos se generan en servidor y se consultan de solo lectura en informacion tecnica avanzada; tipo y unidad existentes conservan su estabilidad. Ayuda, obligatoriedad en nuevas altas y activacion se muestran de forma directa; Orden y validaciones opcionales usa `details`, con minimo/maximo para numeros y longitud maxima para texto. Las listas se editan mediante etiquetas y estado activo; Enter añade una nueva fila de opcion y sus claves se generan en servidor.
- Los grupos son de un solo nivel de campos simples, normales o repetibles; no anidan grupos ni ejecutan formulas o codigo. Permitir varias filas controla la repeticion; Cantidades del grupo expone minimo y maximo de filas. Cada campo hijo se edita en su propio `details`; el editor admite hasta 25 campos hijos y cantidades configurables dentro del rango de 0 a 100 para el minimo y de 1 a 100 para el maximo.
- Desactivar un elemento lo retira de la captura sin eliminar sus datos. Los nuevos requisitos no bloquean retroactivamente los definitivos anteriores.
- Agregar desde biblioteca ofrece dos opciones con el mismo patrón de botones `aria-pressed`: «Elementos guardados» y «Desde otra categoría o subcategoría». En celular se apilan a ancho completo para que cada texto quepa en una línea.
- Importar desde otra categoría reutiliza `CategoryPicker` en modo de nivel final (sin la ficha actual) y una lista de filas: casilla nativa con nombre y resumen a la izquierda, `StatusBadge` a la derecha (violeta «Disponible», naranja «Conflicto», neutro «Ya está en esta ficha») y la nota debajo, alineada con el texto. En celular la insignia baja bajo el nombre. La fila entera es el objetivo de 44 px; las casillas de lo que no se puede importar quedan deshabilitadas.
- «Seleccionar todas las disponibles (n)» aparece solo con más de una disponible. El botón primario dice cuántas se importarán y queda deshabilitado mientras no hay selección o falta Marca para Modelo; ese aviso queda junto al botón. Los errores aparecen en el propio panel con `role="alert"`; al terminar, el foco pasa al mensaje de resultado (`role="status"`), que confirma que el origen no cambió.

### Caracteristicas y registro de activos
- `ConfiguredAssetFields` es el renderer compartido de Vista previa, registro rapido, registro completo y edicion. Muestra solo elementos activos de la ficha y respeta su orden; la vista previa permite probar los mismos controles sin guardar activos. Una ficha vacia muestra un mensaje explicativo, sin campos especificos inferidos.
- Los campos simples ofrecen ocho tipos con controles nativos: Texto corto, Texto largo, Entero, Decimal, Fecha, Sí / No, Selección única y Selección múltiple. Cada campo muestra etiqueta, unidad cuando existe, obligatoriedad y ayuda con los limites configurados; las opciones historicas seleccionadas se identifican y quedan deshabilitadas.
- Las caracteristicas simples comparten una rejilla de dos columnas alineada al inicio, sin secciones verticales/divisores por cada campo. Textos largos y bloques/grupos ocupan el ancho necesario; a40rem o menos todo pasa a una columna. Inputs/selects simples de2,75rem, labels y espacios coherentes; textarea/multiselect conservan altura propia. Los asteriscos tienen explicacion accesible de requisito al finalizar, sin cambiar validaciones o impedir borradores incompletos. No renderizar ayudas vacias ni encabezado/label duplicado para adaptadores simples.
- Marca, Modelo y Número de serie son adaptadores configurables al almacenamiento existente; solo aparecen en captura cuando se agregan a la ficha, sin una segunda copia general obligatoria. Serie conserva Estado de la serie en un `details`. Procesador, RAM, discos y sistema operativo tambien se agregan explicitamente, sin depender del nombre o perfil de la categoria.
- Procesador ofrece detalles avanzados en `details`. RAM permite añadir/quitar hasta 32 modulos y marcar He registrado todos los módulos; solo con esa confirmacion y modulos presentes el total se calcula y queda de solo lectura. Almacenamiento admite hasta 32 discos, cada uno con tecnologia, interfaz, capacidad y unidad GB/TB. Estos bloques reutilizan el almacenamiento anterior; desactivarlos conserva los valores historicos.
- Los grupos de captura usan `fieldset` y `legend` con nombre y numero de fila. Añadir fila/grupo, Subir fila, Bajar fila y Retirar fila son botones nativos, con los extremos de orden y el maximo de filas deshabilitados cuando corresponde. La distribucion permite ajustar las acciones en varias lineas sin recurrir a arrastre como unica interaccion.
- El registro conserva las modalidades rapida y completa; la completa se organiza en Identificación, Características y Control y fotografías. Los tres pasos numerados son visibles tambien en celular, con seleccion violeta y teclado Flechas/Home/End. Codigo, categoria y nombre siguen en la identidad comun: Automático por defecto muestra «Se generará al guardar», sin input vacio/deshabilitado; Manual muestra el campo editable. Codigos asignados siguen visibles y los existentes conservan su inmutabilidad. La fotografia principal confirmada sigue siendo necesaria para finalizar una alta.
- Siguiente es la accion primaria morada a la derecha en pasos1/2, Guardar borrador secundaria y Anterior a la izquierda. Finalizar registro aparece solo en el ultimo paso del completo; el rapido conserva su finalizacion unica. Edicion mantiene Guardar cambios. Un solo cierre con iconoSVG existente, aria-label/title Cerrar formulario y target44×44, con guardia de cambios/archivos pendientes, Escape y restauracion de foco. Superposicion42% de violeta profundo como el expediente. Un mensaje de preparacion en el pie cuando corresponde; Ir a fotografías lleva a su contexto sin otra escritura implicita. Los cambios pendientes deben guardarse antes de finalizar. El contenedor rapido no conserva nombre ARIA cuando deja de ser tabpanel.
- El expediente mantiene su ventana amplia, titulada Detalle del activo, y el historial de caracteristicas, sin panel lateral permanente. Características identifica los campos configurados en captura. Marca/modelo/serie se muestran en el resumen cuando estan configurados o tienen datos conservados; los datos especializados anteriores siguen consultables aunque el bloque ya no este activo para captura.
- La reclasificacion se abre explicitamente desde Cambiar categoría con revisión de compatibilidad dentro del expediente. Muestra destino y resultado de compatibilidad antes de ofrecer los campos de destino, el motivo y Confirmar cambio de categoría; conserva codigo e historia y no copia valores por coincidencia de nombres.

### Buttons
- `.btn` global de 40 px (44 px con puntero táctil), 14 px/600, radio 8 px, icono Lucide de 18 px opcional a la izquierda. Sin desplazamientos al pasar el puntero.
- **Primary** morado con texto blanco; hover #7030BF solo con ratón fino; pressed #5E28A3. **Secondary** blanco con borde; **Soft** fondo de selección con texto morado; **Ghost** sin borde; **Danger** rojo.
- **Icon button** (`.ds-icon-button`) de 40 × 40 (44 táctil) con `aria-label` y `title`.
- **Disabled:** fondo #F2F4F7, texto #8A94A3, sin sombra y cursor no permitido.
- **Focus:** contorno morado de 2 px separado 2 px (`:focus-visible`).

### Tabs
- Botones nativos con `aria-pressed` (no tablist ARIA). Pestañas de sección: texto gris, activa en #7030BF con subrayado morado de 2 px; desplazamiento horizontal sin barra cuando no caben. Pestañas de módulo (`.ds-tabs--module`): segmento blanco con borde; activa en fondo de selección. En celular (≤30rem) las de sección pasan a icono sobre texto (`.ds-tabs--stacked`).

### Chips
- `.ds-badge`: cápsula de 22 px con borde de 1 px, 12 px/600 y texto explícito; variantes primary, success, warning y neutral. Mide lo que su contenido necesita y envuelve si no cabe.

### Cards / Containers
- `.ds-card`: superficie blanca, borde #E2E5EA, radio 8 px, `--ds-shadow-sm`. Relleno de 16 a 24 px según densidad. Sin tarjetas dentro de tarjetas: las subsecciones se separan con borde superior o espacio.
- **Tarjetas de inventario en celular (`InventoryAssetCard Detailed`):** cabecera con foto o icono, código, nombre, marca · modelo, categoría y menú ⋮; datos en dos columnas (Propietaria, Usuaria, Área, Responsable); pie con condición, disponibilidad y «Ver expediente». La tarjeta entera abre el expediente con clic o toque; el teclado usa el botón del pie, sin controles anidados. Asignaciones conserva la variante de botón único.

### Inputs / Fields
- `.ds-input`, `.ds-select` (chevron Lucide propio, sin flecha nativa), `.ds-textarea`: 44 px, fondo blanco, borde #E2E5EA, hover #C9CED6, foco con borde morado y halo `--ds-focus`. Etiqueta encima en 14 px/600; obligatorio con asterisco rojo (`aria-hidden`) y `required`; ayuda en 14 px gris; error en rojo junto al control con `role="alert"` y `aria-invalid`.
- **Disabled:** fondo lienzo, texto secundario y borde discontinuo; **readonly:** fondo lienzo y cursor normal.
- `.ds-search`: lupa Lucide dentro del campo. `.ds-check`: casilla nativa de 18 px con `accent-color` morado y fila táctil de 44 px.

### Otros componentes del sistema
- `.ds-page-header` / `PageHeader.razor`: título, descripción y acciones de la página.
- `.ds-disclosure`: `details` con icono, título y chevron que gira; divulgación progresiva (Configuración avanzada).
- `.ds-alert` (success, danger, warning, info) con icono y texto; `.ds-empty` para estados vacíos con icono, título, explicación y acciones.
- `.ds-menu`: menú contextual con `popover` nativo anclado (`anchor-name`/`position-anchor`) y alternativa centrada donde no hay anclaje.
- `.ds-dialog`: `dialog` nativo con cabecera, cuerpo desplazable y pie; en celular (≤40rem) hoja inferior de hasta 92 % de alto. Escape pasa por el guard de `form-ux.js` (`showEditor`) y C# decide el cierre; nunca `@oncancel:preventDefault`.
- `.ds-savebar`: barra de Guardar/Cancelar fija al borde inferior mientras su formulario está en pantalla, con estado «Cambios sin guardar»; nunca tapa el final del formulario.
- `AppIcon.razor`: iconos Lucide (ISC) incrustados desde `LucideIcons.cs`, generado a partir de lucide 1.32; trazo 2, 24 × 24, heredan `currentColor`. Los nombres anteriores (home, inventory, desktop, disk…) se conservan como alias.

### Navigation
- Menú lateral grafito: placa blanca con el logotipo C&P, nombre del producto, enlaces de 44 px con icono Lucide (Inicio, Inventario, Asignaciones, Categorías y fichas, Mantenimiento), activo en morado con texto blanco. «Próximas etapas / Mantenimientos · Próximamente» se retiró al implementarse el módulo (18/12/2026, local). La nota de entorno («Entorno de pruebas · Solo datos ficticios» con punto ámbar, u «Inventario operativo» con punto verde) queda al pie y no se oculta.
- Encabezado: migas de pan (Inicio › sección) en escritorio y menú de usuario con avatar de iniciales.

### Trace Board
- (Patrón anterior, pendiente de migrar.) Una linea horizontal enlaza hitos ordenados con puntos naranja y etiquetas numeradas. En movil se convierte en una rejilla de dos columnas sin perder el orden ni la descripcion de cada etapa.

## Do's and Don'ts

### Evidencia historica local — Asignaciones contextuales,01/12/2026

Evidencia local registrada para esta implementacion: **112 pruebas aprobadas, 0 fallidas y 10 remotas omitidas de 122**. Las **72 comprobaciones de estado/viewport** se distribuyen en 30 de escritorio, 30 de movil y 12 suplementarias, con **Axe0/overflow0/pageErrors0**, cubriendo los seis tamaños indicados en Layout. Son resultados de la validacion local previa; esta actualizacion documental no ejecuta pruebas nuevas ni repite el contexto de Impeccable.

Comparacion local del mismo recorrido con el codigo fuente baseline `83a`: **14 clics, 6 campos, 10 selecciones y 2 cambios de vista → 5 clics, 2 nombres, 0 selecciones y 0 cambios de vista**. Esta comparacion acotada no reutiliza como baseline los contadores del diagnostico remoto anterior, que incluian intentos invalidos y reintentos. Los antiguos bloqueos que exigian area al responsable y departamento al area, recogidos en `ASSIGNMENT_USABILITY_REVIEW_20261201.md`, describen aquel estado historico; no son requisitos activos de esta interfaz.

En aquella fase la migracion `20261201210110_ContextualAssignments` estaba solo preparada; **se aplico y valido remotamente despues, el03/12**, como indica el estado vigente. Los72checks locales no se suman a los102 actuales. Ninguna de ambas fases certifica camara fisica ni nuevo SHA Live de Render. Se conservan tokens, colores, fuentes, identidad publica, navegacion y expediente amplio existentes.

**Historico — experiencia simplificada local,01/12/2026:** 104 pruebas aprobadas, 0 fallidas y 10 remotas omitidas de 114; 62 comprobaciones de estado/viewport. En aquella fase `20261201144321_SimplifiedInventoryExperience` estaba solo preparada; su aplicacion y validacion remota posteriores corresponden a la evidencia historica de `SIMPLIFIED_UX_NEON_VALIDATION.md` citada al inicio, no a la nueva migracion contextual.

**Historico superado para esta experiencia —30/11/2026:** la ficha unificada anterior registro 107 pruebas, 132 comprobaciones responsive y 42 funcionales sobre Neon/Cloudinary reales, con Axe0/overflow0/pageErrors0 en seis tamaños y correccion del solapamiento de codigos largos. Esa evidencia corresponde a la implementacion anterior y no valida remotamente la experiencia simplificada. Referencia historica: CONFIGURABLE_FORMS_NEON_VALIDATION.md; preparacion operativa: ../RELEASE_READINESS.md. No presentar fixtures como activos reales ni un GET publico como validacion visual autenticada; camara fisica/Safari no quedan certificados por estas comprobaciones.

### Do:
- **Do** reservar el morado para acción, selección y foco, y el ámbar para avisos de entorno y advertencias.
- **Do** tomar tokens y componentes de `design-system.css` antes de escribir CSS propio en un módulo.
- **Do** mostrar claramente cuando una funcion aun no esta conectada.
- **Do** reducir columnas por prioridad y apilar formularios en pantallas estrechas.
- **Do** usar SVG de trazo consistente para todos los iconos.
- **Do** partir de una ficha nueva vacia y mantener iguales los campos especificos y su orden en vista previa, registro rapido, completo y edicion.
- **Do** mantener la biblioteca compacta y alineada al inicio, con seleccion de subseccion visible y comunicada mediante `aria-pressed`.

### Don't:
- **Don't** inventar metricas, activos o actividad empresarial para llenar estados vacios.
- **Don't** usar emojis, degradados, tarjetas dentro de tarjetas ni bordes que repitan el de su contenedor.
- **Don't** usar el color como unico indicador de estado.
- **Don't** presentar modulos futuros como acciones disponibles.
- **Don't** inferir campos por el nombre o perfil de una categoria, imponer Marca/Modelo/Serie como campos generales ni aplicar versiones de biblioteca automaticamente a otras fichas.
