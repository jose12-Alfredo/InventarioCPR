---
name: InventarioCPR
description: Precision operativa para expedientes tecnologicos permanentes.
colors:
  cpr-violet: "#6d0dff"
  cpr-violet-dark: "#3f087f"
  cpr-violet-soft: "#eee5ff"
  cpr-orange: "#f39400"
  canvas: "#f6f7fb"
  surface: "#ffffff"
  ink: "#24262b"
  muted: "#626773"
  border: "#dee1e8"
  positive: "#19724c"
  danger: "#b42318"
  violet-shell-text: "#e2d8ee"
  violet-shell-bright: "#e8e0f2"
  violet-shell-muted: "#baa8d1"
  violet-shell-subtle: "#a996c1"
  violet-shell-caption: "#bfaed5"
  violet-brand-caption: "#cdbbe5"
  violet-copy-soft: "#ddd0f5"
  violet-copy-muted: "#d5c8e9"
  violet-line: "#cdb4fa"
  violet-icon-border: "#d6c1fb"
  orange-border: "#e9c47f"
  orange-ink: "#855000"
  orange-icon-border: "#f0c26d"
  orange-icon-ink: "#9a5d00"
  positive-border: "#bde3d0"
  positive-icon-border: "#aedbc6"
  violet-border: "#d2baff"
  disabled-ink: "#858a95"
  error-soft: "#fff0ee"
  error-border: "#f0b5ae"
  error-shell-border: "#e4a9a2"
  error-ink: "#791d14"
typography:
  display:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "clamp(2rem, 4vw, 3.75rem)"
    fontWeight: 720
    lineHeight: 1.02
    letterSpacing: "-0.035em"
  headline:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "clamp(1.35rem, 2vw, 1.85rem)"
    fontWeight: 690
    lineHeight: 1.15
    letterSpacing: "-0.02em"
  hero-detail:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "clamp(2rem, 3.3vw, 3.5rem)"
    fontWeight: 690
    lineHeight: 1.15
  page-title:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "clamp(2rem, 3vw, 3rem)"
    fontWeight: 720
    lineHeight: 1.02
  title:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "1.05rem"
    fontWeight: 680
    lineHeight: 1.25
  panel-title:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "1.1rem"
    fontWeight: 680
    lineHeight: 1.25
  empty-title:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "1.3rem"
    fontWeight: 680
    lineHeight: 1.25
  body:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.55
  label:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "0.78rem"
    fontWeight: 680
    lineHeight: 1.3
  body-large:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "clamp(1rem, 1.4vw, 1.15rem)"
    fontWeight: 400
    lineHeight: 1.55
  nav:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "0.88rem"
    fontWeight: 610
    lineHeight: 1.3
  topbar:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "0.9rem"
    fontWeight: 700
    lineHeight: 1.3
  small:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "0.87rem"
    fontWeight: 400
    lineHeight: 1.4
  note:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "0.82rem"
    fontWeight: 400
    lineHeight: 1.35
  caption:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "0.72rem"
    fontWeight: 400
    lineHeight: 1.3
  micro:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "0.68rem"
    fontWeight: 400
    lineHeight: 1.3
  nav-label:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "0.66rem"
    fontWeight: 720
    lineHeight: 1.3
  mobile-display:
    fontFamily: "Aptos, Segoe UI, Arial, sans-serif"
    fontSize: "2.2rem"
    fontWeight: 720
    lineHeight: 1.02
rounded:
  sm: "0.5rem"
  md: "0.75rem"
  lg: "1rem"
  pill: "999px"
spacing:
  xs: "0.5rem"
  sm: "0.75rem"
  md: "1rem"
  lg: "1.5rem"
  xl: "2rem"
components:
  button-primary:
    backgroundColor: "{colors.cpr-violet}"
    textColor: "{colors.surface}"
    rounded: "{rounded.sm}"
    padding: "0.7rem 1.05rem"
    height: "2.875rem"
  button-primary-hover:
    backgroundColor: "{colors.cpr-violet-dark}"
  card:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.ink}"
    rounded: "{rounded.md}"
    padding: "1.5rem"
  input:
    backgroundColor: "{colors.canvas}"
    textColor: "{colors.ink}"
    rounded: "{rounded.sm}"
    padding: "0.65rem 0.8rem"
    height: "2.75rem"
---

# Design System: InventarioCPR

**Registro compacto aprobado03/12/2026:** altura intrínseca, campos simples44px, composición compartida entre completo/rápido/edición/preview.122checksUI(108+14),15comprobaciones funcionales agrupadas y suite local112/0/10; revisión Impeccable fresca/delta ship. Usuario aprobó comparativas y autorizó publicación tras Release/secretos. Acabado puntual validado con18checks adicionales: estados del principal, disabled/readonly, cierreicono44×44 y backdrop42% como expediente. Antes/después y límites en `REGISTRATION_LAYOUT_REVIEW.md`; ninguna migración nueva ni cambio de servicios remotos/DP/configuración Render.

**Estado vigente — Asignaciones contextuales, validacion real03/12/2026:** migracion `20261201210110_ContextualAssignments` aplicada solo en la rama autorizada de pruebas, suite122/0/0 y102 comprobaciones estado/viewport (60recorridos+36suplementarias+6delta) en seis tamaños sobre Neon/Cloudinary reales. Sin violaciones Axe detectadas/overflow/pageErrors; reglas automatizadas incompletas y limites documentados en CONTEXTUAL_ASSIGNMENTS.md. Revision Impeccable fresca/delta ship; foco restaurado al cancelar/reutilizar, error corregido desaparece y nombres completos de area/inspector/organizacion ajustan linea. Identidad/tokens intactos. Publicacion main autorizada tras verificaciones; no acredita SHA Live de Render.

**Evidencia historica — experiencia simplificada anterior,01/12/2026:** esa version se valido con Neon/Cloudinary reales: 84 comprobaciones de viewport/estado en seis tamaños, recorridos visibles de escritorio/movil con 42 clics, 20 entradas, 7 selecciones y 0 claves tecnicas, 114 pruebas aprobadas, renombrado con identidad estable y finalizacion con principal confirmada. Impeccable detector[] y revisor remoto ship, sin P0/P1. Capturas ux-neon-* ignoradas; `SIMPLIFIED_UX_NEON_VALIDATION.md`. La interfaz/tokens no cambiaron durante aquella validacion. Estos resultados no validan remotamente las asignaciones contextuales actuales; los anteriores 104/0/10 y 62 checks tambien son evidencia historica separada.

## Overview

**Creative North Star: "La Mesa de Pruebas"**

InventarioCPR combina la familiaridad de una herramienta empresarial con la precision de una prueba de imprenta. La interfaz es clara, medida y orientada al trabajo prolongado: el violeta identifica el shell, el naranja marca puntos de registro y el lienzo frio mantiene la lectura descansada.

Las marcas de registro, reticulas finas y numerales tabulares expresan trazabilidad sin convertir la aplicacion en una imitacion fisica. La densidad es moderada; cada area de trabajo conserva jerarquia, aire y estados honestos.

**Key Characteristics:**
- Shell violeta estable sobre un lienzo gris frio.
- Superficies blancas con bordes finos y profundidad ambiental.
- Naranja reservado para hitos, progreso y pequenos puntos de registro.
- Controles web familiares, etiquetas directas y estados redundantes.

## Colors

La paleta CPR usa violeta para identidad y seleccion, naranja para hitos puntuales y neutros frios para las superficies de trabajo.

### Primary
- **Violeta CPR:** shell, acciones primarias, iconos activos y foco.
- **Violeta profundo:** sidebar y superficies de firma con texto blanco.
- **Violeta de prueba:** fondos seleccionados y estados suaves.

### Secondary
- **Naranja de registro:** puntos de posicion, progreso y acentos pequenos; no llena regiones extensas.

### Neutral
- **Lienzo frio:** fondo general de trabajo.
- **Papel blanco:** tarjetas, topbar y campos principales.
- **Tinta:** titulos y texto de alta prioridad.
- **Tinta secundaria:** descripciones y metadatos.
- **Linea tecnica:** bordes, divisores y estructura tabular.

**The Registration Ink Rule.** El naranja senala un hito concreto; nunca compite con la accion primaria violeta.

**The Honest State Rule.** Estado, texto e iconografia deben seguir siendo comprensibles sin depender solo del color.

## Typography

**Display Font:** Aptos, con Segoe UI y Arial como respaldo.
**Body Font:** Aptos, con Segoe UI y Arial como respaldo.

**Character:** Una sola voz sans serif de oficina mantiene continuidad entre titulos, formularios y tablas. El contraste proviene de escala, peso y espacio, no de mezclar familias.

### Hierarchy
- **Display** (720, escala fluida, 1.02): titulos principales cortos, con ajuste compacto.
- **Headline** (690, escala fluida, 1.15): secciones y mensajes operativos.
- **Title** (680, 1.05rem, 1.25): tarjetas, paneles y encabezados de tabla.
- **Body** (400, 1rem, 1.55): contenido con un maximo recomendado de 68 caracteres.
- **Label** (680, 0.78rem): campos, estados y metadatos; mayusculas solo para agrupaciones breves.

**The One Voice Rule.** La jerarquia tipografica se resuelve con peso, escala y espacio; no se agregan fuentes decorativas a pantallas operativas.

## Layout

El shell usa sidebar fija en escritorio, topbar persistente y un lienzo central limitado a 88rem. El contenido aplica separaciones fluidas entre 2rem y 4rem. Inicio puede usar una composicion asimetrica; los modulos operativos priorizan paneles de ancho completo y rejillas alineadas.

Los cortes son guiados por el contenido. En inventario, el listado mantiene todo su espacio y el expediente se abre en una ventana modal amplia y centrada en escritorio y tablet, con foto e identidad lado a lado. En celular, el detalle ocupa la pantalla completa, con cabecera y acciones persistentes y un cuerpo desplazable. El listado cambia de tabla a tarjetas segun el ancho disponible de su contenedor; no reserva una columna para el detalle. A 48rem, la sidebar se reemplaza por un menu movil nativo con `details`. En los telefonos mas estrechos, filtros, formularios y acciones ocupan una sola columna cuando dos columnas ya no conservan etiquetas completas.

La tabla de Inventario conserva nueve columnas: Foto, Codigo, Activo, Categoria, Area, Responsable, Condicion, Disponibilidad y Acciones. Cambia a tarjetas cuando el contenedor del listado mide como maximo 61.99rem; las tarjetas usan dos columnas entre 42rem y 61.99rem y una por debajo de 42rem. Es una regla de ancho de contenedor, no una reserva de espacio para un panel lateral. Las celdas muestran su contenido completo: codigo, nombre, empresas y condicion envuelven (overflow-wrap:anywhere), sin elipsis, nowrap ni overflow oculto, y la fila crece segun el contenido. La etiqueta de condicion envuelve con radio .75rem y el punto alineado a la primera linea, igual en tabla, tarjetas y expediente (`INVENTORY_TABLE_CONTAINMENT.md`).

Las tarjetas del listado usan tres regiones dentro de un solo boton: cabecera con miniatura e identidad (codigo, nombre, categoria), datos de propietaria/area/responsable a ancho completo y pie con etiquetas compactas y Ver expediente/flecha. Foto limitada a48px solo en cabecera; Flex con wrap apila la identidad si el texto ampliado no deja ancho suficiente. Nombre y metadatos completos, sin elipsis/nowrap/line-clamp; palabras extensas ajustan mediante overflow-wrap:anywhere. Etiquetas miden su contenido y envuelven, no barras estiradas; accion en flujo normal sin superponer datos. La altura sigue el contenido, sin reserva vacia; filas de datos no reservan una columna de etiquetas para todas sus lineas.

El minimo raiz se limita a `min(20rem,100%)` para no ensanchar el lienzo a640px cuando el usuario duplica el texto. Se verifican viewport de layout/visual y limites de hijos, no solo innerWidth o scroll del documento. Correccion local04/12 en INVENTORY_CARDS_RESPONSIVE_REVIEW.md: antes/despues Chromium/WebKit26, tabla1440PNGidenticos, tarjetas/seis tamaños y pruebas de texto largo/fotografia/estados. Sin publicar hasta revision del usuario; tokens/tabla/esquema/reglas preservados.

En Categorias y Biblioteca reutilizable, catalogo y editor comparten una superficie blanca. La lista se alinea al inicio y conserva tarjetas compactas sin estirarse para igualar la altura del editor. A 64rem o menos, el catalogo se contrae y Cambiar categoría permite desplegarlo con su busqueda; la lista usa dos columnas de tarjetas. A 48rem o menos, solo el nombre seleccionado y Cambiar categoría forman una barra compacta persistente; Nueva categoría vacía permanece en el flujo normal. A 40rem o menos, lista y campos administrativos pasan a una columna, el panel usa relleno de 1rem y los botones de subseccion comparten el ancho disponible.

La edicion contextual de una caracteristica se abre en un dialogo nativo: escritorio distribuye editor y vista previa en vivo en dos columnas; a 48rem o menos ocupa la pantalla completa y apila el contenido. Cabecera y pie con Guardar/Cancelar permanecen visibles sobre el cuerpo desplazable. La rejilla propia de los bloques de captura configurados pasa de dos columnas a una a 48rem o menos. Filas de grupo y discos usan `fieldset` con ancho minimo cero; acciones de fila y modulos RAM permiten ajuste de linea. Las barras de acciones y los selectores de subseccion tambien se ajustan en varias lineas, conservando etiquetas completas, seleccion violeta y foco visible.

Los dialogos de registro rapido/completo y edicion usan **altura intrinseca segun el contenido**, sin alturas fijas ni minimos de pantalla. El limite es el viewport disponible, con margenes de1rem en escritorio y0,5rem en celular; `visualViewport` ajusta el espacio disponible sin certificar un teclado fisico. Cabecera y pie no encogen; solo el cuerpo desplaza. `overflow:clip` en ventana/formulario impide que el navegador desplace tambien el exterior al enfocar controles. Las antiguas alturas736/850px quedan superadas por esta correccion aprobada.

### Regla responsive e Impeccable

"Todo desarrollo o modificación visual de InventarioCPR debe diseñarse de forma responsive para computadora, tablet y celular. El agente debe consultar y aplicar la skill Impeccable disponible, ejecutar las verificaciones pertinentes y validar visualmente el resultado antes de declarar terminada la tarea".

- En inventario, escritorio prioriza tabla y filtros horizontales; el detalle usa una ventana centrada independiente del ancho del listado.
- Tablet adapta el listado y conserva la ventana amplia de detalle con controles tactiles de al menos 44x44 px.
- Celular transforma tablas en tarjetas, usa detalle modal a pantalla completa y formularios por pasos sin desplazamiento horizontal.
- La principal del detalle se muestra sin recorte y abre con clic o teclado un segundo dialogo para verla completa. Cerrar la imagen restaura foco y contexto del expediente; Escape no debe cerrar ambos dialogos.
- Toda entrega visual se revisa a 360x800, 390x844, 768x1024, 1024x768, 1440x900 y 1920x1080, incluyendo carga, vacio, error, foco, teclado y controles principales.
- Las fotografias reales conservan su proporcion; cuando no existen, se utiliza el placeholder aprobado por categoria sin fabricar evidencia.
- La adaptacion visual nunca justifica modificar datos, persistencia o reglas empresariales.
- Validar individualmente tarjetas, contenedores, textos, etiquetas, selectores, botones, formularios, modales y tablas: limites exteriores/interiores, solapamientos y recortes. No esconder defectos de distribucion con overflow:hidden/clip o elipsis. La regla de AGENTS.md aplica a todos los modulos actuales y futuros; medir la pagina completa sin inspeccionar cada elemento no acredita una validacion responsive.

## Elevation & Depth

La profundidad es ambiental y escasa. Bordes de un pixel definen la mayoria de superficies; las sombras separan paneles principales y menus flotantes sin halos decorativos.

### Shadow Vocabulary
- **Ambient low:** sombra corta para paneles operativos en reposo.
- **Ambient raised:** sombra con desplazamiento y difusion para el bloque principal y el menu movil.

**The Border First Rule.** Una superficie se delimita primero con tono y borde; la sombra solo refuerza jerarquia real.

## Shapes

Los controles usan esquinas compactas de 0.5rem, los paneles 0.75rem y los bloques de portada 1rem. Los estados breves pueden usar capsulas. Las marcas de registro son circulos cruzados de linea fina; aparecen como firma puntual, nunca como patron repetido en todos los componentes.

## Components

### Indicadores y filtros de inventario
- Exactamente tres indicadores compactos e interactivos: Total de activos, Activos libres y Activos ocupados. Mantienen tres columnas en celular con etiqueta y cifra apiladas dentro del control; numeros tabulares y seleccion violeta explicita. La accion de alta completa se llama Nuevo activo y la columna general, Activo.
- Valores de PostgreSQL sobre definitivos, segun empresa/filtros y antes de paginar. Libres + Ocupados = Total; la disponibilidad se aplica a las filas despues del desglose. Conciliacion pendiente se comunica aparte, no como cuarto indicador o tercer estado.
- Empresa propietaria en filtros principales; empresa usuaria, area del activo, responsable y disponibilidad en filtros desplegables. Empresa y area no sustituyen la custodia.

### Modulo Asignaciones
- Refinamiento07/12: título operativo2rem como Inventario; sin introducción que retrase los activos. Regreso secundario junto al título, navegación de dos vistas con selección subrayada y44px táctiles. Buscador con lupa toma el ancho disponible y comparte fila con Filtros; opciones desplegadas en flujo normal. Total/Libres/Ocupados de tamaño uniforme. Solo en Asignaciones, tarjetas con relleno reducido y centro flexible para alinear pies por fila; nombres completos. Tabla con más ancho para identidad. La barra global queda fuera de esta fase. Evidencia y capturas habituales/extremas: `ASSIGNMENT_ASSET_LIST.md`.
- La entrada muestra activos definitivos con tabla compacta o tarjetas compartidas de Inventario, según el ancho del contenedor. Búsqueda visible, filtros secundarios desplegables, tres indicadores compactos y acciones Asignar activo/Gestionar asignación. Carga progresiva en tarjeta y botón accesible; restauración de foco tras gestionar el activo. Capturas en `ASSIGNMENT_ASSET_LIST.md`.
- El expediente amplio presenta «Asignación actual» con acciones discretas junto a cada dato, etiquetas de disponibilidad compactas y valores largos con ajuste de línea. La edición contextual conserva el expediente abierto; los diálogos nativos tienen cuerpo desplazable, pie accesible y advertencia si guardan en catálogo compartido. Transferir y devolver son acciones aparte. Evidencia en `ASSET_CONTEXT_EDITING.md`.
- Ruta `/asignaciones`, con acceso al equipo desde `/asignaciones?equipo={id}` dentro del expediente amplio existente.
- El camino principal es **Activo seleccionado → Empresa → Responsable → Confirmar asignacion**. Solo admite activos definitivos; los borradores se finalizan en Inventario con su fotografia. Un activo libre abre el formulario de asignacion; uno ocupado muestra Transferir a otra persona y Liberar / registrar devolución. El resumen conserva identidad, responsable, empresa y disponibilidad; datos actuales, informacion adicional, otras operaciones e historial se consultan mediante `details`.
- Asignar y consultar y Empresas, personas y áreas son vistas separadas con seleccion visible mediante `aria-pressed`; Volver al inventario conserva el acceso publico al listado. Los catalogos generales mantienen lista/editor en dos columnas y se apilan bajo 48rem. Las altas necesarias para asignar se resuelven en contexto, sin cambiar de vista ni agregar un lateral permanente al inventario. El expediente conserva su ventana amplia y su navegacion existente.
- Empresa propietaria y empresa usuaria siguen siendo dimensiones independientes. La casilla La empresa usuaria es la misma que la propietaria se inicia marcada solo cuando no hay una usuaria distinta ya registrada: si falta usuaria o coincide con la propietaria. Desmarcarla muestra el segundo selector. Abrir el activo o el formulario no escribe ni normaliza esos datos; la eleccion se aplica unicamente al confirmar.
- El area administrativa del activo, el area de la persona y el departamento son **opcionales**. Un responsable nuevo puede crearse solo con su nombre, activo y habilitado para recibir activos por defecto desde Crear responsable, y ser elegible sin area, departamento ni estructura organizacional. No se crean organizaciones genericas ni se exige que el area del activo coincida con la de la persona. Una persona no necesita cuenta Identity; el codigo de personal es opcional y los identificadores internos no son una tarea cotidiana.
- Crear/Editar empresa propietaria, empresa usuaria, responsable, area o persona que inspecciono abre `ContextDirectoryEditor`: un unico `dialog` nativo compacto, de hasta 36rem, con foco inicial, foco visible, restauracion al cerrar y acciones Guardar/Cancelar. El cuerpo se desplaza mientras cabecera y pie permanecen accesibles; en celular conserva margenes compactos y acciones de ancho compartido. Los cambios pendientes requieren confirmacion antes de descartarse.
- Crear/Editar area desde una persona, o departamento desde un area, reutiliza **ese mismo dialogo** con una pila de borradores. Guardar selecciona la entidad padre y vuelve al editor anterior conservando lo escrito; Volver sin guardar descarta solo el nivel actual tras confirmar cuando corresponde. No se apilan ventanas modales ni se pierde el borrador de la asignacion. La comprobacion de nombres similares permite Usar existente y exige confirmar homonimos de personas/areas cuando corresponde, sin fusionar identidades por nombre.
- El editor avisa explicitamente: Se guarda en el catálogo aunque después cancele la asignación. Guardar una entidad es una persistencia propia y explicita: la nueva entrada queda seleccionada al regresar, con aviso de que el catalogo esta guardado y la asignacion aun no esta confirmada. Cancelar la asignacion no deshace esas altas; abrir o explorar el editor no guarda automaticamente.
- La confirmacion principal guarda **clasificacion y custodia atomicamente**, con revision/custodia esperada, solicitud idempotente y auditoria: si falla, no se guarda ninguna parte de esa asignacion. Las altas de catalogo explicitamente guardadas conservan su persistencia independiente. Cambiar solo empresa o área sigue disponible en Otras operaciones como guardado independiente que conserva la custodia. Transferir cierra y abre custodias atomicamente; devolver conserva empresas e historial. Libre/Ocupado sigue derivado de la custodia, no de un selector manual ni de una inspeccion supuesta.
- Registrar una inspección en este movimiento es una opcion explicita en asignacion, transferencia o devolucion. Al activarla se elige la persona que realmente comprobo y se registran las condiciones fisicas/operativas observadas de entrega y/o recepcion segun el movimiento. No se preselecciona al responsable ni a la cuenta conectada como inspector; la misma persona puede elegirse si realmente inspecciono. Sin inspeccion no se inventan hechos ni se cambian condiciones anteriores. La conciliacion tampoco inventa fechas antiguas: una fecha original solo se registra cuando se declara conocida.
- El pie de confirmacion es sticky, tambien en movil, respeta el area segura y mantiene Cancelar/Confirmar y el resultado de la accion accesibles. Los errores de campo aparecen junto al control; los errores globales de una operacion aparecen junto a sus acciones, y los de carga/seleccion en el contexto correspondiente. Los fallos de envio llevan el foco al error de campo o global sin borrar el formulario; exitos usan `role="status"` y errores `role="alert"`. Los nombres seleccionados se repiten completos bajo los selectores con ajuste de linea; titulos, acciones y campos pueden envolver sin desbordamiento horizontal. A 40rem o menos las vistas y campos se apilan en una columna.

### Acceso y cuentas
- Acceso, Cambiar contraseña, Administración de usuarios y avisos se generan en `AccountPages.cs`: paginas completas del servidor que funcionan sin JavaScript, con la paleta documentada, Aptos y controles de 44 px o mas. No añadir estilos por pantalla.
- Cada resultado tiene una pagina que explica que hacer: sin permiso, contraseña cambiada, demasiados intentos. Nunca una respuesta vacia.
- El mensaje de error va arriba del formulario y el campo equivocado recibe el foco; lo escrito se conserva, salvo las contraseñas. Los nombres y correos largos envuelven completos.
- La identidad del entorno se muestra en la navegacion: «Inventario operativo · Información real» o el aviso de pruebas. No debe ocultarse.

### Catalogo de categorias
- Compatibilidad de diálogos: Escape cancela el cierre nativo inmediatamente en JS y C# decide el descarte después. No usar modificadores Razor que el compilador emita como atributos literales; `@oncancel:preventDefault` producía InvalidCharacterError y fallo batch2 en WebKit26. No requiere rediseñar ni esconder el aviso global. Regresión/capturas en CATEGORY_SAFARI_RECOVERY.md.
- Carga de administrador con estado explicito; si falla datos/interaccion, alerta local y Reintentar carga con boton secundario existente. Mantener controles dependientes deshabilitados hasta estar realmente listo y habilitarlos despues de recuperacion comprobada. No ocultar el error global de Blazor ni afirmar que un error de circuito es de Safari por su nombre. No cambiar la identidad visual para un fallo de red; evidencia y limites en CATEGORY_SAFARI_RECOVERY.md.
- Subcategorias: cada principal se expande con un boton propio de 44 px unido a la tarjeta (flecha que gira 90 grados, 160 ms, respeta movimiento reducido). Empiezan contraidas; la busqueda abre las coincidencias y el grupo seleccionado queda abierto. La lista las muestra con sangria bajo su categoria principal y el texto de ubicacion usa «Principal › Subcategoria» en tabla, tarjetas y expediente. Inventario, Asignaciones y el registro usan un mismo selector jerarquico (`CategoryPicker`): boton de 44 px con la ruta elegida y panel nativo con busqueda, principales contraidas y flecha para abrirlas (en celular, panel inferior con titulo y cierre). Si al abrirse el panel no cabe en la pantalla, su altura se limita al espacio disponible y la lista se desplaza dentro. Los filtros ofrecen «Todo en Principal»; el registro solo categorias finales activas y nunca elige solo. La reclasificacion conserva `optgroup` nativo. En escritorio el catalogo se desplaza de forma independiente junto al editor.
- Ruta `/categorias`, titulada Categorías y fichas, con dos tareas: Categorías y Biblioteca reutilizable. Categorias ofrece busqueda, Nueva categoría vacía y lista con codigo, estado y conteos de definitivos y borradores. La escritura del catalogo corresponde a Administrador y Sistemas; los controles de escritura quedan deshabilitados sin permiso.
- Toda categoria nueva comienza con cero campos especificos, cualquiera sea su nombre o perfil historico. Datos prioriza nombre visible y descripcion opcional; Configuración avanzada reune el prefijo opcional para codigos de activos, icono, activacion y codigo interno generado de solo lectura. Cambiar el prefijo no renumera activos existentes; el nombre y el perfil no agregan Marca, Modelo, Serie ni bloques informaticos.
- Datos, Características y Vista previa organizan el editor; las dos ultimas se habilitan tras guardar la categoria. Tanto estos selectores como Categorías/Biblioteca reutilizable son botones nativos con `aria-pressed`, no un tablist ARIA. La seleccion aplica fondo violeta suave, borde violeta y texto violeta profundo; el foco conserva un contorno violeta de 2px separado 2px del control. La misma seleccion explicita identifica la categoria o entrada de biblioteca abierta.
- Caracteristicas prioriza nombres comprensibles, tipo, obligatoriedad y estado; permite crear caracteristicas o grupos, agregar desde biblioteca y reordenar con Subir/Bajar. Editar un elemento abre el dialogo contextual con vista previa en vivo, foco inicial, restauracion del foco al cerrar y confirmacion antes de descartar cambios. Las acciones incluyen el nombre del elemento. La ficha vacia explica que solo se agregan las caracteristicas necesarias.
- Duplicar esta configuración se despliega con `details`, solicita un nombre nuevo y copia campos, bloques, grupos y validaciones, sin activos ni valores; el identificador interno se genera en servidor. Auditoría de la ficha tambien usa divulgacion nativa; los mensajes de resultado usan `role="status"` y los errores, `role="alert"`.

### Biblioteca reutilizable y editor de especificaciones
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
- **Shape:** rectangulo compacto con esquinas suaves y altura minima de 2.875rem.
- **Primary:** violeta CPR, texto blanco y sombra corta; se oscurece al pasar el puntero.
- **Estados del principal de registro:** reposo/foco usan violeta CPR; hover oscuro solo con raton fino, pressed oscuro tambien en tactil. Al soltar touch vuelve al tono base, sin hover retenido ni color diferente por dispositivo.
- **Focus:** contorno violeta visible fuera del control.
- **Disabled:** fondo gris, texto atenuado y cursor de no disponible; nunca aparenta ejecutar una accion.
- **Nombre accesible de la foto:** incluye el texto visible en cada estado. Durante la carga conserva «Cargando fotografía…» junto a la accion «Ver imagen completa» y el nombre del activo; al cargar conserva la accion y el activo.

### Chips
- **Style:** capsula blanca o tonal con borde de un pixel, punto de estado y etiqueta breve.
- **State:** cada tono conserva contraste y texto explicito.

### Cards / Containers
- **Corner Style:** paneles operativos de 0.75rem; bloques editoriales de 1rem.
- **Background:** papel blanco sobre lienzo frio.
- **Shadow Strategy:** ambiental y subordinada al borde.
- **Internal Padding:** de 1.25rem a 2rem segun densidad.
- **Tarjetas de inventario en celular:** el boton obtiene su nombre accesible del contenido visible y antepone «Ver expediente de» solo para lectores de pantalla; no sustituye ese contenido con un `aria-label`.

### Inputs / Fields
- **Style:** borde tecnico, fondo gris muy claro y etiqueta encima.
- **Focus:** contorno violeta de alto contraste.
- **Disabled:** conserva legibilidad, reduce contraste de accion y muestra cursor no disponible.
- **Registro/renderer compartido:** editables en superficie blanca; disabled con lienzo, tinta secundaria, borde discontinuo y cursor no permitido; readonly con lienzo y cursor normal. La distincion no depende solo de color ni altera requisitos o permisos.

### Navigation
- La sidebar violeta mantiene agrupaciones cortas. El elemento activo se invierte a blanco, conserva icono violeta y recibe un punto naranja de registro. En movil se usa un `summary` con nombre accesible y un panel vertical de ancho completo.

### Trace Board
- Una linea horizontal enlaza hitos ordenados con puntos naranja y etiquetas numeradas. En movil se convierte en una rejilla de dos columnas sin perder el orden ni la descripcion de cada etapa.

## Do's and Don'ts

### Evidencia historica local — Asignaciones contextuales,01/12/2026

Evidencia local registrada para esta implementacion: **112 pruebas aprobadas, 0 fallidas y 10 remotas omitidas de 122**. Las **72 comprobaciones de estado/viewport** se distribuyen en 30 de escritorio, 30 de movil y 12 suplementarias, con **Axe0/overflow0/pageErrors0**, cubriendo los seis tamaños indicados en Layout. Son resultados de la validacion local previa; esta actualizacion documental no ejecuta pruebas nuevas ni repite el contexto de Impeccable.

Comparacion local del mismo recorrido con el codigo fuente baseline `83a`: **14 clics, 6 campos, 10 selecciones y 2 cambios de vista → 5 clics, 2 nombres, 0 selecciones y 0 cambios de vista**. Esta comparacion acotada no reutiliza como baseline los contadores del diagnostico remoto anterior, que incluian intentos invalidos y reintentos. Los antiguos bloqueos que exigian area al responsable y departamento al area, recogidos en `ASSIGNMENT_USABILITY_REVIEW_20261201.md`, describen aquel estado historico; no son requisitos activos de esta interfaz.

En aquella fase la migracion `20261201210110_ContextualAssignments` estaba solo preparada; **se aplico y valido remotamente despues, el03/12**, como indica el estado vigente. Los72checks locales no se suman a los102 actuales. Ninguna de ambas fases certifica camara fisica ni nuevo SHA Live de Render. Se conservan tokens, colores, fuentes, identidad publica, navegacion y expediente amplio existentes.

**Historico — experiencia simplificada local,01/12/2026:** 104 pruebas aprobadas, 0 fallidas y 10 remotas omitidas de 114; 62 comprobaciones de estado/viewport. En aquella fase `20261201144321_SimplifiedInventoryExperience` estaba solo preparada; su aplicacion y validacion remota posteriores corresponden a la evidencia historica de `SIMPLIFIED_UX_NEON_VALIDATION.md` citada al inicio, no a la nueva migracion contextual.

**Historico superado para esta experiencia —30/11/2026:** la ficha unificada anterior registro 107 pruebas, 132 comprobaciones responsive y 42 funcionales sobre Neon/Cloudinary reales, con Axe0/overflow0/pageErrors0 en seis tamaños y correccion del solapamiento de codigos largos. Esa evidencia corresponde a la implementacion anterior y no valida remotamente la experiencia simplificada. Referencia historica: CONFIGURABLE_FORMS_NEON_VALIDATION.md; preparacion operativa: ../RELEASE_READINESS.md. No presentar fixtures como activos reales ni un GET publico como validacion visual autenticada; camara fisica/Safari no quedan certificados por estas comprobaciones.

### Do:
- **Do** reservar el naranja para hitos de registro y estados con significado.
- **Do** mostrar claramente cuando una funcion aun no esta conectada.
- **Do** reducir columnas por prioridad y apilar formularios en pantallas estrechas.
- **Do** usar SVG de trazo consistente para todos los iconos.
- **Do** partir de una ficha nueva vacia y mantener iguales los campos especificos y su orden en vista previa, registro rapido, completo y edicion.
- **Do** mantener la biblioteca compacta y alineada al inicio, con seleccion de subseccion visible y comunicada mediante `aria-pressed`.

### Don't:
- **Don't** inventar metricas, activos o actividad empresarial para llenar estados vacios.
- **Don't** convertir marcas de imprenta en decoracion abundante o ruido de fondo.
- **Don't** usar el color como unico indicador de estado.
- **Don't** presentar modulos futuros como acciones disponibles.
- **Don't** inferir campos por el nombre o perfil de una categoria, imponer Marca/Modelo/Serie como campos generales ni aplicar versiones de biblioteca automaticamente a otras fichas.
