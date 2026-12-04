# Tarjetas de Inventario — revisión responsive local, 04/12/2026

## Estado y alcance

**Implementado localmente, sin staging, commit ni push.** El usuario debe revisar las capturas antes de autorizar publicación. Solo presentación de tarjetas, un ajuste del mínimo de ancho raíz y documentación; no reglas de negocio, migraciones, servicios Application, Neon, Cloudinary, Data Protection, credenciales ni configuración Render.

Se conserva la tabla de escritorio y la apertura actual del expediente. Los cortes existentes siguen dependiendo del contenedor: tarjetas de una columna por debajo de42rem, dos columnas entre42rem y61,99rem y tabla por encima. Las tarjetas largas crecen según su contenido; no tienen altura fija ni se recortan para parecer compactas.

## Causas comprobadas

- La tarjeta mantenía tres columnas para **foto / información / flecha**. La foto ocupaba una columna durante toda la altura, reduciendo innecesariamente el espacio para empresa, área y responsable.
- El bloque central tenía Grid con tracks automáticos; su `min-width:0` exterior no bastaba para neutralizar tamaños intrínsecos de hijos con `white-space:nowrap` y Flex. Nombre/categoría/empresa se recortaban mediante elipsis, y el responsable podía invadir la flecha.
- Libre/Ocupado eran hijos directos de Grid y se estiraban horizontalmente. El límite del listado con overflow ocultaba parte del desbordamiento, por lo que un documento sin scroll horizontal podía tener tarjetas incorrectas.
- En ampliación de texto se descubrió otro mínimo estructural: `html{min-width:20rem}` pasaba a640px con fuente raíz32px. En Chromium móvil `innerWidth` crecía a640 aunque el viewport visual seguía midiendo390px. Comparar solo con `innerWidth` daba un falso positivo de contención.

La captura original se reprodujo con contenido largo local. **48inspecciones de tarjetas del estado anterior presentaron incidencias** de límites, recorte, solapamiento o etiqueta estirada. Las incidencias repetidas de un mismo texto no se cuentan como fallos empresariales distintos.

## Distribución corregida

### Cabecera

Miniatura, código, nombre y categoría. El nombre tiene la mayor jerarquía; código violeta compacto y categoría secundaria. La miniatura solo afecta a esa cabecera, no al ancho de los datos inferiores. Su tamaño se limita a48px; la cabecera Flex permite envolver y dar todo el ancho a la identidad cuando el texto ampliado deja poco espacio a su lado.

### Datos

Propietaria, área del activo y responsable con etiquetas claras y nombres completos. Cada fila usa todo el ancho y deja que el texto continúe bajo su etiqueta, sin reservar una columna vacía de etiquetas para todas las líneas. Texto de datos14px a escala normal, nombre16px, sin elipsis ni límites de líneas; `overflow-wrap:anywhere` también permite palabras sin espacios dentro de los límites admitidos por el modelo.

### Pie

Condición técnica y Libre/Ocupado son etiquetas de ancho según contenido, con wrap cuando hace falta. Ver expediente y su flecha tienen un espacio propio que puede pasar a la línea siguiente. No se usa una flecha absoluta sobre los datos ni una barra de estado de ancho completo.

La tarjeta sigue siendo **un único botón nativo**: cabecera, datos, etiquetas y acción visual activan el mismo expediente. No hay enlaces, botones o inputs anidados. Enter/Espacio y tacto funcionan. Borradores muestran Retomar borrador y no inventan disponibilidad.

### Mínimos y escritorio

`html` usa ahora `min-width:min(20rem,100%)`: conserva el mínimo habitual cuando cabe y lo limita al ancho disponible al aumentar texto. No es un `overflow:hidden` añadido para ocultar el problema. Los contenedores de tarjeta usan mínimos encogibles, columnas `minmax(0,1fr)` donde corresponden y Flex con wrap. No se cambiaron estilos de tabla, columnas, acciones de escritorio o vista de expediente.

## Capturas comparativas reales

**Izquierda: antes; derecha: después.** PNG completos del mismo contenido, resolución y motor; composición con `ffmpeg hstack`, sin reconstruir ni retocar controles. Los cambios de UUID entre reinicios locales no cambian las etiquetas o relaciones visibles.

| Vista | Comparación | Antes | Después |
|---|---|---|---|
| Celular, WebKit26,390×844 |[Comparación](.impeccable/review/inventory-cards-compare-mobile.png)|[Antes](.impeccable/review/inventory-cards-before-webkit26-390x844.png)|[Después](.impeccable/review/inventory-cards-after-webkit26-390x844.png)|
| Tablet, WebKit26,768×1024 |[Comparación](.impeccable/review/inventory-cards-compare-tablet.png)|[Antes](.impeccable/review/inventory-cards-before-webkit26-768x1024.png)|[Después](.impeccable/review/inventory-cards-after-webkit26-768x1024.png)|
| Tabla escritorio, Chromium1440 |[Comparación](.impeccable/review/inventory-cards-compare-desktop-table.png)|[Antes](.impeccable/review/inventory-table-before-chromium-1440.png)|[Después](.impeccable/review/inventory-table-after-chromium-1440.png)|

Los archivos de tabla1440 **son idénticos byte por byte antes/después en cada motor, Chromium y WebKit26**. Además se compararon texto, anchos de columnas y alturas de filas en1440×900 y1920×1080: igualdad exacta. Esto incluye el último ajuste del mínimo raíz y de texto ampliado; no solo la primera versión de la corrección.

Capturas adicionales: `inventory-cards-{before,after}-{chromium,webkit26}-{resolución}.png`, texto130/200% y fallback de fotografía. Evidencia ignorada por Git bajo `.impeccable/review/`; no assets que se publiquen con la aplicación.

## Fixtures y entorno

Chrome visible y WebKit **26.0 real** (Playwright1.55/build2203) en Windows, HTTPS7493, PostgreSQL17loopback55441, Identity ficticia y fotografías PNG sintéticas servidas desde memoria por los endpoints reales de fotos.

Seis activos definitivos ficticios preparados **solo en una base desechable local**, más un borrador: tres libres/tres ocupados, tres con foto/tres sin foto. Los registros sin foto representan explícitamente casos legacy existentes; no se relajó la regla de fotografía de las nuevas altas. Son fixtures de renderizado preparados en el harness, no altas empresariales ni un supuesto recorrido de registro de esos seis bienes.

- Laptop y cámara con nombres descriptivos largos realistas.
- Empresa «Consorcio de Publicidad, Producción Audiovisual y Servicios Integrales del Oriente Sociedad Anónima».
- Responsable «María Fernanda del Carmen Rodríguez Fernández de la Vega».
- Área y categoría de producción audiovisual con nombres largos.
- Caso extremo: nombre190caracteres sin espacios, empresa150, responsable180, área110, categoría larga sin separadores y condición95caracteres.
- Vacíos: sin empresa, área o responsable; Operativo, revisión preventiva, En reparación, No funcional y condición no registrada.

Las relaciones de custodia y las consultas de disponibilidad son las existentes; no se añadió un estado ni selector manual. El almacenamiento de fotos de prueba no es Cloudinary. No se cargó ni modificó ningún dato remoto.

## Verificación ejecutada

### Matriz normal

**12checks de resolución/motor**:360×800,390×844,768×1024,1024×768,1440×900,1920×1080 en Chromium y WebKit26. **48inspecciones de tarjetas visibles** en los tamaños que muestran tarjetas; los tamaños de escritorio comprueban la tabla.

Para cada tarjeta se midieron:

- Límites del botón respecto al viewport de layout, además del viewport visual registrado.
- Rectángulos de todos los hijos visibles, overflow interno y alturas recortadas.
- Rectángulos de texto reales mediante Range, sin aceptar texto visible recortado por un ancestro.
- Solapamientos entre texto, imagen, icono y regiones de contenido.
- Ancho de disponibilidad frente a su texto/padding, para detectar estiramiento artificial.
- Ausencia de controles interactivos anidados.

**Resultado final:0incidencias de tarjetas,0violaciones Axe detectadas,0overflow horizontal del documento en escala normal y0errores JavaScript de página.** Detector de fuentes Impeccable `[]` (regex, sin sustituir inspección del render). No se afirma certificación integral de accesibilidad ni de todos los módulos por esos resultados.

### Uso real y contenido dinámico

**36registros suplementarios/funcionales**, incluidos:

- **24aperturas de expediente:** seis activos ×390/768 ×dos motores. Pulsar cabecera abre el ID/nombre correcto; modal contenido y cabecera/pie accesibles; Escape vuelve a la tarjeta exacta con foco.
- Enter, Espacio y toque sintetizado en Ver expediente, sin controles anidados.
- Texto raíz130% y200%: las tarjetas se mantienen dentro de390px de layout/viewport visual, sin texto/etiquetas fuera o superpuesto. La cabecera pasa a apilada cuando corresponde. Se corrigió la discrepancia de Chromium detectada por revisión de capturas, no se aceptó solo el primer informe numérico.
- Borrador: sin Libre/Ocupado y Retomar borrador funcional.
- Búsqueda sin resultados y recuperación del listado.
- Fallo real de descarga de fotos inyectado en el navegador: se muestra el placeholder existente, sin eliminar evidencia o desbordar la tarjeta.

Son **38inspecciones de tarjetas adicionales** en ampliación/borrador/fallo de imagen,86en total con la matriz. La medición del texto ampliado registra el ancho de `documentElement.clientWidth` y `visualViewport`; no se confunde con el `innerWidth` que puede crecer por desbordamiento.

### Revisión y comprobaciones

Impeccable aplicado con contexto/producto/diseño/patrones existentes, referencias de layout/craft y revisión independiente de fuentes/capturas. La revisión detectó estrechamiento con texto200% y luego una discrepancia real de viewport en Chromium: **ambos corregidos y recapturados**. Revisión delta final: **ship para las tarjetas**, sin P0/P1 ni P2 propios de ellas.

Build Release **0errores/0advertencias**. Suite segura local: **119aprobadas/0fallidas/10remotasomitidas de129**, opt-ins solo loopback; no se repitieron casos remotos. El último delta fue CSS, verificado con Build y matrices/interacciones completas. No se agregaron tests que solo reflejen el markup de este cambio reversible.

## Límite detectado fuera de las tarjetas

Al simular texto raíz130/200%, algunos controles del **encabezado global preexistente** exceden su viewport. Se registran en `unmodifiedShellOverflow`; no se ocultaron del informe ni se interpreta que la aplicación completa esté certificada a200%. Las tarjetas sí permanecen contenidas tras la corrección del mínimo raíz. No se rediseñó ese encabezado dentro del alcance aprobado de tarjetas. La tabla normal de escritorio mantiene las capturas idénticas.

No se probó un iPhone físico: WebKit26en Windows, viewport y tacto sintetizado aproximan su motor/comportamiento, sin certificar hardware, teclado virtual, cámara ni todas las particularidades de iOS.

## Evidencia externa y estado de entrega

`C:\Users\jose1\AppData\Local\Temp\opencode\inventory-cards-20261204`: `before.result.json`, `after.result.json`, `interactions.result.json`, guiones, fixtures locales y logs. `auth.private.json` no se versiona. La preparación solo aplica las migraciones ya existentes a una base local desechable; no se genera ninguna migración.

Markdown actualizado: `AGENTS.md` con regla permanente por elemento para todos los módulos, `DESIGN.md`, `PRODUCT.md`, `.opencode/MEMORY.md`, brief de la superficie y este informe. Código queda en worktree para revisión visual, **sin staging/commit/push**. El archivo ajeno `design_referencias/` se conserva intacto.

Cierre verificado: hostHTTPS7493 yPG55441 detenidos, cero bases locales `inventariocpr_*` restantes antes de apagar el cluster. Capturas/resultados/guiones conservados. `git diff --check` correcto, índice vacío y HEADbase `74d9478`; ningún commit o push en esta fase. Los assets de evidencia siguen ignorados por Git. No diferencias en Application, Infrastructure/modelos/migraciones, Program o tests del producto.
