# Registro compacto — corrección UX/UI local, 03/12/2026

## Estado y alcance

**Diseño revisado y aprobado por el usuario** en las comparativas de computadora, tablet y celular. Publicación mediante commit/push a `main` autorizada después del cierre Release/documentación/secretos. El SHA se acredita comprobando Git local/remoto después del push, no por este texto. Aplica a Nuevo activo, Registro rápido, Retomar borrador, Editar activo y al renderer compartido de Vista previa de categorías. Conserva identidad CPR, categorías dinámicas, códigos automáticos/manuales, borradores, finalización con fotografía principal confirmada, campos/bloques configurables e historia.

## Acabado posterior a la aprobación visual

Sin rediseñar la distribución aprobada, se revisaron los cuatro detalles solicitados:

- **Principal consistente:** violeta `#6D0DFF` en reposo/foco. `#3F087F` solo durante hover con ratón fino o al presionar; touch vuelve al violeta base al soltar y no conserva hover oscuro. Disabled conserva su estado neutro existente. Los cambios están acotados al formulario.
- **Campos:** editables blancos; deshabilitados con fondo lienzo, texto atenuado, borde discontinuo y cursor no permitido. Campos readonly, incluido RAM calculada, usan lienzo y cursor normal; no se hacen editables ni se cambia su lógica. El renderer compartido aplica el mismo patrón en preview.
- **Cierre accesible:** se reutiliza `AppIcon` de cierre del expediente, sin otra librería ni glifo textual, con `aria-label`/`title="Cerrar formulario"`, SVG decorativo y botón44×44. Conserva guardia de cambios/archivos pendientes, Escape y retorno de foco.
- **Superposición:** baja de62% a42% de violeta profundo, exactamente el patrón ya usado por el expediente amplio; no se modifica su diseño.

Validación dirigida posterior: **18checks estado/resolución** (identificación, RAM readonly y condición física realmente deshabilitada mediante No aplica × seis tamaños) más seis registros de estados de puntero. Valores CSS computados contrastados para reposo/hover/foco/pressed/touch, control blanco/lienzo/borde/cursor, alpha0,42 y cierre44×44. Cero violaciones Axe detectadas, overflow o errores de página; cabecera/pie accesibles y un solo cuerpo desplazable. Descartar/rechazar descarte/Escape/foco comprobados. Revisor Impeccable delta **ship, sin P0/P1/P2 nuevos**. Dos checks móviles mantienen `color-contrast` incompleto, no una violación confirmada ni certificación integral.

Capturas reales finales `registration-polish-{identity-rest,readonly-calculated,disabled-control}-{resolución}.png`; resultados `polish.result.json` externos. Los122checks y15comprobaciones de persistencia inferiores son la evidencia de la implementación aprobada, no un supuesto rerun completo de esos flujos por el delta menor. Las comparativas originales se conservan como las que aprobó el usuario.

No se modificaron servicios/reglas de negocio, modelos, migraciones, Neon, Cloudinary, Data Protection ni credenciales. El entorno de navegador utilizó PostgreSQL17 **loopback55441**, Identity ficticia local y almacenamiento de imágenes sintéticas en memoria. Se aplicaron únicamente las migraciones existentes a bases locales desechables para preparar el harness; **no se generó ninguna migración ni se ejecutó actualización remota**. El proveedor DP efímero del harness solo transporta la sesión de prueba y no modifica el llavero de la aplicación.

## Diagnóstico comprobado

1. `.field` era Grid con alineación/filas automáticas. El bloque de código contenía modo, input de código sin generar y ayudas; la categoría compartía su fila y estiraba su selector hasta **110px**.
2. El diálogo completo imponía46rem y el rápido850px, con cuerpo `flex:1`, incluso para una ficha mínima. Esos valores eran decisiones anteriores de diseño, sustituidas por la instrucción actual del usuario.
3. El renderer envolvía cada característica simple en una sección vertical independiente, pero dentro seguía usando una rejilla de dos columnas: campos a medio ancho, numerosos divisores y demasiado desplazamiento.
4. Siguiente tenía aspecto secundario y estaba separado de las acciones de guardado; Finalizar registro aparecía desde el primer paso. Cerrar/Cancelar y mensajes de preparación se repetían.
5. Con contenido extenso, `overflow:hidden` permitía que el navegador desplazara programáticamente el diálogo exterior al enfocar/abrir filas. Medir solo overflow horizontal y botones no descubría que la cabecera se había salido de vista.

## Implementación

### Ventana y distribución

- Altura **intrínseca** (`fit-content`/auto), limitada únicamente por el viewport disponible y los márgenes. Sin altura mínima de pantalla ni alturas fijas de736/850px. Cambiar paso/categoría/filas recalcula la altura.
- Formulario Flex con cuerpo `flex:0 1 auto`, `min-height:0`, límite máximo de viewport; cabecera y pie no encogen. Diálogo/formulario usan `overflow:clip`; solo el cuerpo tiene desplazamiento vertical. La página de fondo conserva el bloqueo mientras está abierto.
- Campos alineados al inicio; inputs y selects simples de **2,75rem /44px** a escala normal. Textareas y selección múltiple conservan su altura propia. Los campos ya no se estiran para igualar un vecino con ayudas adicionales.
- Dos columnas de características simples en escritorio/tablet cuando hay espacio; textos largos, grupos, CPU/RAM/discos ocupan el ancho necesario. En celular se apilan en una columna. Control y observaciones comparten dos columnas en escritorio amplio y vuelven a flujo vertical en tamaños menores.
- Mismos componentes `ConfiguredAssetFields` y `CharacteristicFields` en registro/edición/preview; no se duplicó una implementación para que solo las capturas de un formulario se vieran bien.

### Identificación, pasos y acciones

- Automático antes de generar: **«Se generará al guardar»**, sin input vacío de solo lectura ni falso campo deshabilitado. Después se muestra el código asignado; Manual muestra el campo editable. Los códigos de definitivos conservan su inmutabilidad existente.
- Asteriscos con aclaración visible y texto accesible **requerido para finalizar**. El borrador sigue admitiendo datos incompletos; no se añadieron requisitos HTML que impidan su guardado. Las ayudas configuradas, rangos y errores reales permanecen.
- Tres pasos numerados, selección violeta explícita y etiquetas adaptables. Se conservan semántica de tabs y teclado Flechas/Home/End; en móvil también son visibles y operables. Cambiar paso restaura el inicio del cuerpo, sin arrastrar el scroll anterior.
- **Siguiente** es la acción primaria morada a la derecha en pasos1/2; **Guardar borrador** es secundaria; **Anterior** queda a la izquierda. **Finalizar registro** solo aparece en el último paso del registro completo; el rápido conserva su finalización única. Edición mantiene Guardar cambios y navegación.
- Una sola acción visible **Cerrar**, con Escape, aviso de descarte y restauración del foco. Archivos pendientes y fotos confirmadas mantienen sus protecciones anteriores.
- Un solo mensaje de preparación en el pie cuando corresponde; requisitos de foto visibles en su contexto, sin repetir párrafos en cabecera/cuerpo/pie. Se eliminaron ayudas vacías y la falsa indicación de categoría ausente cuando ya estaba seleccionada.

## Comparación medida sobre el mismo contenido

Antes: HEAD `de49cca7bdbe87900f62af7339abefee88f33671`, sin cambios locales de esta corrección. Después: worktree actual. Misma categoría local con tres campos simples, misma pantalla y estado. Las dos versiones se capturaron desde el navegador real; no son maquetas ni imágenes generadas.

| Estado | Resolución | Antes | Después |
|---|---|---:|---:|
| Identificación, altura de ventana |1440×900|736px|451px|
| Selector de categoría |1440×900|110px|44px|
| Características, tres campos |1440×900|736px y37px de scroll interno|406px, sin scroll|
| Control y fotografías |1440×900|736px y265px de scroll interno|672px, sin scroll|
| Registro rápido, tres campos |1440×900|850px y380px de scroll interno|766px, sin scroll|
| Identificación, tablet |768×1024|736px|451px|
| Características, tablet |768×1024|736px|406px|
| Registro rápido, tablet |768×1024|850px y376px de scroll interno|762px, sin scroll|
| Identificación, celular |390×844|844px y126px de scroll interno|575px, sin scroll|
| Características, celular |390×844|844px y119px de scroll interno|529px, sin scroll|

Control en tablet mide900px porque contiene controles, observaciones/verificación y fotografía; cabe sin scroll en1024px. En móvil o con contenido extenso se limita al espacio disponible y se desplaza **solo el cuerpo**; no se promete mostrar todos los campos simultáneamente.

### Densidad según la ficha

Medición1440×900 en Características del formulario completo:

| Características simples | Altura | Cuerpos desplazables |
|---:|---:|---:|
|0|286px|0|
|1|318px|0|
|3|406px|0|
|10|670px|0|
|20|868px, límite del viewport|1|

En el rápido:647/678/766px con0/1/3campos; con10/20campos llega al límite868px y utiliza un cuerpo desplazable. La altura responde al contenido, no a una reserva de pantalla vacía.

## Capturas comparativas

**Izquierda: antes; derecha: después.** Composiciones hechas con `ffmpeg hstack` sobre las capturas originales completas, sin reconstruir, recortar contenido ni retocar controles. Los PNG son evidencia local ignorada, no assets que se envían con el producto.

| Dispositivo | Comparación | Original antes | Original después |
|---|---|---|---|
| Computadora1440×900 |[Antes/después](.impeccable/review/registration-compare-desktop.png)|[Antes](.impeccable/review/registration-before-identity-1440x900.png)|[Después](.impeccable/review/registration-after-identity-1440x900.png)|
| Tablet768×1024 |[Antes/después](.impeccable/review/registration-compare-tablet.png)|[Antes](.impeccable/review/registration-before-identity-768x1024.png)|[Después](.impeccable/review/registration-after-identity-768x1024.png)|
| Celular390×844 |[Antes/después](.impeccable/review/registration-compare-mobile.png)|[Antes](.impeccable/review/registration-before-identity-390x844.png)|[Después](.impeccable/review/registration-after-identity-390x844.png)|

También se conservaron `registration-{before,after}-{characteristics,control,quick}-{resolución}.png` en los tres tamaños, `registration-matrix-*`, `registration-journey-*` y `registration-supplement-*` para contenido extenso, fotografía, edición, errores y teclado/espacio reducido.

## Validación ejecutada

### Navegador real y revisión visual

Chrome visible, HTTPS local7491, componentes Blazor reales, servicios de aplicación y persistencia local real. No se sustituyó el formulario por HTML estático ni se guardaron fixtures por APIs de escritura para fingir recorridos.

- **108 comprobaciones estado/resolución de matriz:** por cada tamaño,5fichas(0/1/3/10/20) en completo y rápido, Identificación, Control, ficha compleja con3módulos RAM/3discos/3filas repetibles y5vistas previas correspondientes.
- **14 comprobaciones suplementarias:** preview con los ocho tipos y captura con los ocho tipos en seis tamaños, error numérico recuperable y espacio disponible390×500. Texto largo, select múltiple, fechas, booleano, decimal/entero y campo requerido probados mediante sus controles reales.
- Seis tamaños: **360×800,390×844,768×1024,1024×768,1440×900,1920×1080**. **122 checks UI únicos**, sin sumar recapturas/reintentos. Matriz108 repetida después de corregir los dos P2 finales.
- En la matriz se midieron alturas uniformes de44px para controles simples, cero overflow horizontal, como máximo un cuerpo desplazable, `scrollTop=0` del diálogo exterior, cabecera visible, pie pegado a su borde y acciones visibles/no obstruidas de al menos44px. No se aceptó una captura solo porque el documento no desbordaba.
- **Sin violaciones Axe detectadas ni errores de página** en los checks. Algunas comprobaciones `color-contrast` quedaron incompletas; no equivalen a contraste certificado para toda combinación/tecnología asistiva. La ambigüedad ARIA del contenedor genérico en rápido fue corregida: ya no conserva `aria-labelledby` al retirar `tabpanel`.
- Uso real de Tab/Shift+Tab y ciclo de foco del modal; Flechas/Home/End; Escape con conservar/descartar; retorno al botón que abrió; error por falta de categoría con foco; error por número fuera de rango y corrección; apertura/cierre con tacto sintetizado. Espacio390×500 simula reducción de viewport, **no un teclado virtual físico**.
- Inspección visual de capturas desktop/tablet/móvil antes/después y estados vacíos/largos/errores. Revisor independiente Impeccable **ship**; dos P2 corregidos (ARIA genérica y acciones secundarias pegadas), revisor delta **ship, resueltos**. Detector de fuentes `[]`, con límites de escaneo regex; no se usa como sustituto de inspección del render.

### Recorridos de persistencia

**15 comprobaciones funcionales agrupadas**, cinco por computadora/tablet/celular:

1. Cambios pendientes, intento de cerrar y decisión de conservar el formulario.
2. Crear ficha técnica con3módulos de8GB y total calculado24GB,3discos y3filas de grupo; reordenar, guardar y retomar con valores/orden conservados.
3. Código automático; guardar borrador; Finalizar deshabilitado sin principal; seleccionar/subir/confirmar imagen sintética local y finalizar.
4. Editar nombre/procesador del definitivo, guardar conservando ID/código/foto y consultar historia especializada desde el expediente.
5. Registro rápido manual con tres campos, código explícito, borrador y finalización con foto.

Seis activos definitivos/seis fotos sintéticas locales en el recorrido final. Preparaciones/reintentos anteriores y reinicios del harness fueron locales y desechables; no se agregaron datos remotos. Las últimas dos correcciones ARIA/gap no modificaron persistencia; la matriz completa y capturas finales se repitieron tras ellas.

### Comprobaciones de código

- Build Release: **0errores /0advertencias**.
- Suite segura local Release: **112 aprobadas /0fallidas /10 remotas omitidas de122**, con cuatro opt-ins loopback y opt-ins remotos desactivados. No repetir pruebas persistentes de Neon por una corrección visual.
- No nuevos tests que reflejen únicamente markup; se ejercitaron los flujos existentes mediante browser y regresiones locales.
- Sin diferencias en Application, modelos/migraciones, DP, Cloudinary ni configuración runtime. El cambio de Enter en pasos1/2 avanza como Siguiente; no altera los requisitos ni la autoridad de guardado/finalización del servidor.
- Diff/estado revisados; material ajeno `design_referencias/` conservado y excluido. La fase inicial no hizo staging/commit/push; la autorización posterior de arriba cubre la publicación revisada tras Release/secretos.

## Evidencia y límites

Directorio externo `C:\Users\jose1\AppData\Local\Temp\opencode\registration-layout-20261203`: `before.metrics.json`, `after.metrics.json`, `matrix.result.json`, `supplement.result.json`, `journey.result.json`, guiones y logs del harness. `auth.private.json` contiene únicamente sesión local ficticia y no se versiona. Capturas bajo `.impeccable/review/` ignoradas también para publicación.

Esta validación no certifica Safari/Firefox, lector de pantalla o hardware táctil/cámara/teclado físico. No acredita una nueva versión Live de Render ni servicios externos. La prueba de foto verificó el flujo real de la aplicación con almacenamiento **de prueba en memoria**, no Cloudinary. No se debe presentar la suite remota122/0/0 de asignaciones anterior como resultado de esta corrección local.

**Cierre de la fase inicial:** host HTTPS7491 y PostgreSQL55441 detenidos; se comprobaron cero bases `inventariocpr_*` restantes en el cluster local antes de apagarlo. Solo se retiraron las bases desechables del harness/tests; capturas, guiones y resultados se conservan. `git diff --check` pasó y HEADbase era `de49cca`, sin commit/push en aquella fase. El harness se reinició únicamente en loopback para los18checks de acabado posteriores; el cierre Release y la publicación se documentan con su evidencia propia.

## Cierre Release autorizado

- `dotnet build InventarioCPR.slnx -c Release --no-restore`: **0errores/0advertencias**.
- `dotnet publish InventarioCPR/InventarioCPR.csproj -c Release --no-build --no-restore -o <directorio externo>`: **195archivos**. Boot Blazor/JS y Skia Linux presentes; sin `.env`, secretos, certificados/claves privadas, configuración Development, OpenCode, capturas o artefactos del harness.
- Auditoría exacta de **256archivos candidatos del repositorio y195del paquete**, incluidos binarios del paquete, contra ocho valores secretos locales distintos: **cero coincidencias**, sin imprimir valores ni abrir conexiones remotas. Ensamblado publicado SHA-256 `C4965E37E105A2B07A79F326BF4F0730B4149E5E051A0572CA50EC16C415297D`. Resultado externo `registration-layout-release-20261203/release.result.json`; no es un escaneo de todos los secretos históricos de Git.
- Markdown actualizado con aprobación y límites; diseño/tokens conservados. No diferencias en servicios Application, persistencia/modelos/migraciones, configuración runtime, fotos/DP ni credenciales. Las reglas permanentes de `AGENTS.md` siguen vigentes; publicación exclusivamente mediante Git autorizado, sin deploy manual ni ajustes de Render.
- Tras los18checks finales se detuvieron otra vez HTTPS7491 y PostgreSQL55441, con cero bases `inventariocpr_*` locales restantes. Capturas/resultados conservados; ninguna limpieza o escritura remota.
- Commit/push a `main` autorizados. El SHA definitivo se confirma por igualdad de HEAD y `git ls-remote origin refs/heads/main`; un push puede activar Auto-Deploy existente, pero no demuestra el nuevo SHA Live de Render.
