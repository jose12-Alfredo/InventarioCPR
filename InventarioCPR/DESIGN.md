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

**Evidencia real posterior01/12/2026:** la interfaz simplificada descrita se validó con Neon/Cloudinary reales:84checksviewport/estado en seis tamaños,recorridos visiblesdesktop/móvil42clics20entradas7selecciones0clavestécnicas,114testsaprobados,renombradoconidentidadestableyfinalizaciónconprincipalconfirmada. Impeccabledetector[]yrevisorremotoship,sinP0/P1. Capturasux-neon-*ignoradas; `SIMPLIFIED_UX_NEON_VALIDATION.md`. La interfaz/tokens no cambiaron en esta fase de validación; resultados locales104/0/10y62checks siguen como historia separada.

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

La tabla de Inventario conserva nueve columnas: Foto, Codigo, Activo, Categoria, Area, Responsable, Condicion, Disponibilidad y Acciones. Cambia a tarjetas cuando el contenedor del listado mide como maximo 61.99rem; las tarjetas usan dos columnas entre 42rem y 61.99rem y una por debajo de 42rem. Es una regla de ancho de contenedor, no una reserva de espacio para un panel lateral.

En Categorias y Biblioteca reutilizable, catalogo y editor comparten una superficie blanca. La lista se alinea al inicio y conserva tarjetas compactas sin estirarse para igualar la altura del editor. A 64rem o menos, el catalogo se contrae y Cambiar categoría permite desplegarlo con su busqueda; la lista usa dos columnas de tarjetas. A 48rem o menos, solo el nombre seleccionado y Cambiar categoría forman una barra compacta persistente; Nueva categoría vacía permanece en el flujo normal. A 40rem o menos, lista y campos administrativos pasan a una columna, el panel usa relleno de 1rem y los botones de subseccion comparten el ancho disponible.

La edicion contextual de una caracteristica se abre en un dialogo nativo: escritorio distribuye editor y vista previa en vivo en dos columnas; a 48rem o menos ocupa la pantalla completa y apila el contenido. Cabecera y pie con Guardar/Cancelar permanecen visibles sobre el cuerpo desplazable. La rejilla propia de los bloques de captura configurados pasa de dos columnas a una a 48rem o menos. Filas de grupo y discos usan `fieldset` con ancho minimo cero; acciones de fila y modulos RAM permiten ajuste de linea. Las barras de acciones y los selectores de subseccion tambien se ajustan en varias lineas, conservando etiquetas completas, seleccion violeta y foco visible.

El dialogo de registro rapido conserva como regla efectiva una altura de `min(850px, calc(100dvh - 2rem))`, tambien al abrir fotografias. En celular ocupa el viewport disponible; el cuerpo se desplaza y el pie mantiene accesibles el estado de preparacion y las acciones.

### Regla responsive e Impeccable

"Todo desarrollo o modificación visual de InventarioCPR debe diseñarse de forma responsive para computadora, tablet y celular. El agente debe consultar y aplicar la skill Impeccable disponible, ejecutar las verificaciones pertinentes y validar visualmente el resultado antes de declarar terminada la tarea".

- En inventario, escritorio prioriza tabla y filtros horizontales; el detalle usa una ventana centrada independiente del ancho del listado.
- Tablet adapta el listado y conserva la ventana amplia de detalle con controles tactiles de al menos 44x44 px.
- Celular transforma tablas en tarjetas, usa detalle modal a pantalla completa y formularios por pasos sin desplazamiento horizontal.
- La principal del detalle se muestra sin recorte y abre con clic o teclado un segundo dialogo para verla completa. Cerrar la imagen restaura foco y contexto del expediente; Escape no debe cerrar ambos dialogos.
- Toda entrega visual se revisa a 360x800, 390x844, 768x1024, 1024x768, 1440x900 y 1920x1080, incluyendo carga, vacio, error, foco, teclado y controles principales.
- Las fotografias reales conservan su proporcion; cuando no existen, se utiliza el placeholder aprobado por categoria sin fabricar evidencia.
- La adaptacion visual nunca justifica modificar datos, persistencia o reglas empresariales.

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
- Ruta `/asignaciones`, con acceso al equipo desde `/asignaciones?equipo={id}` dentro del expediente amplio existente.
- Operaciones e historial y Empresas, personal y areas son vistas separadas con seleccion visible. Los catalogos usan lista/editor en dos columnas y se apilan bajo 48rem, sin agregar un lateral permanente al listado de inventario.

### Catalogo de categorias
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

### Caracteristicas y registro de activos
- `ConfiguredAssetFields` es el renderer compartido de Vista previa, registro rapido, registro completo y edicion. Muestra solo elementos activos de la ficha y respeta su orden; la vista previa permite probar los mismos controles sin guardar activos. Una ficha vacia muestra un mensaje explicativo, sin campos especificos inferidos.
- Los campos simples ofrecen ocho tipos con controles nativos: Texto corto, Texto largo, Entero, Decimal, Fecha, Sí / No, Selección única y Selección múltiple. Cada campo muestra etiqueta, unidad cuando existe, obligatoriedad y ayuda con los limites configurados; las opciones historicas seleccionadas se identifican y quedan deshabilitadas.
- Marca, Modelo y Número de serie son adaptadores configurables al almacenamiento existente; solo aparecen en captura cuando se agregan a la ficha, sin una segunda copia general obligatoria. Serie conserva Estado de la serie en un `details`. Procesador, RAM, discos y sistema operativo tambien se agregan explicitamente, sin depender del nombre o perfil de la categoria.
- Procesador ofrece detalles avanzados en `details`. RAM permite añadir/quitar hasta 32 modulos y marcar He registrado todos los módulos; solo con esa confirmacion y modulos presentes el total se calcula y queda de solo lectura. Almacenamiento admite hasta 32 discos, cada uno con tecnologia, interfaz, capacidad y unidad GB/TB. Estos bloques reutilizan el almacenamiento anterior; desactivarlos conserva los valores historicos.
- Los grupos de captura usan `fieldset` y `legend` con nombre y numero de fila. Añadir fila/grupo, Subir fila, Bajar fila y Retirar fila son botones nativos, con los extremos de orden y el maximo de filas deshabilitados cuando corresponde. La distribucion permite ajustar las acciones en varias lineas sin recurrir a arrastre como unica interaccion.
- El registro conserva las modalidades rapida y completa; la completa se organiza en Identificación, Características y Control y fotografías, con progreso por pasos en celular. Codigo, categoria y nombre siguen en la identidad comun: las altas ofrecen Automático/Manual, con Automático por defecto, y los codigos existentes son de solo lectura. La fotografia principal confirmada sigue siendo necesaria para finalizar una alta. La configuracion determina los campos especificos, no sustituye estos controles comunes.
- Guardar borrador y Finalizar registro son acciones explicitas separadas. El pie comunica la preparacion para finalizar y los requisitos pendientes; Ir a fotografías conduce al siguiente paso cuando corresponde. Los cambios pendientes deben guardarse antes de finalizar.
- El expediente mantiene su ventana amplia, titulada Detalle del activo, y el historial de caracteristicas, sin panel lateral permanente. Características identifica los campos configurados en captura. Marca/modelo/serie se muestran en el resumen cuando estan configurados o tienen datos conservados; los datos especializados anteriores siguen consultables aunque el bloque ya no este activo para captura.
- La reclasificacion se abre explicitamente desde Cambiar categoría con revisión de compatibilidad dentro del expediente. Muestra destino y resultado de compatibilidad antes de ofrecer los campos de destino, el motivo y Confirmar cambio de categoría; conserva codigo e historia y no copia valores por coincidencia de nombres.

### Buttons
- **Shape:** rectangulo compacto con esquinas suaves y altura minima de 2.875rem.
- **Primary:** violeta CPR, texto blanco y sombra corta; se oscurece al pasar el puntero.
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

### Navigation
- La sidebar violeta mantiene agrupaciones cortas. El elemento activo se invierte a blanco, conserva icono violeta y recibe un punto naranja de registro. En movil se usa un `summary` con nombre accesible y un panel vertical de ancho completo.

### Trace Board
- Una linea horizontal enlaza hitos ordenados con puntos naranja y etiquetas numeradas. En movil se convierte en una rejilla de dos columnas sin perder el orden ni la descripcion de cada etapa.

## Do's and Don'ts

### Estado verificado local —01/12/2026

La experiencia simplificada cuenta con 104 pruebas locales aprobadas, 0 fallidas y 10 remotas omitidas de 114; 62 comprobaciones de estado/viewport en navegador real de escritorio y celular, incluida la matriz de seis tamaños indicada en Layout. Esta funcionalidad no se valido contra Neon/Cloudinary remotos. La migracion `20261201144321_SimplifiedInventoryExperience` esta solo preparada, no aplicada; esta evidencia no acredita publicacion ni despliegue.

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
