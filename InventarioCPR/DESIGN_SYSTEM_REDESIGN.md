# Sistema de diseño C&P y rediseño de Categorías y fichas — 14/12/2026

**Estado: subido a GitHub (`main`) el 14/12/2026 con autorización del usuario («subí el rediseño igual»), sin publicar en Render.** No se tocaron Render, Neon, Cloudinary, Data Protection, credenciales ni migraciones. No cambió ninguna regla de negocio ni la base de datos.

## Qué se hizo

- **Sistema de diseño central** (`wwwroot/css/design-system.css`): tokens `--ds-*` (color, tipografía, espaciado de 4 px, radios, sombras, controles de 40/44 px) y componentes `.ds-*` (botones, pestañas, tarjetas, campos, búsqueda, divulgación, etiquetas, avisos, vacíos, menú contextual con `popover`, diálogos, barra de guardado, avatar). Los alias `--cpr-*` anteriores apuntan a los valores nuevos, así que todos los módulos toman la paleta e Inter.
- **Inter** autoalojada (`wwwroot/fonts/`, OFL) y precargada. **Lucide** (ISC) en `Components/Shared/LucideIcons.cs`, generado desde lucide 1.32; `AppIcon` conserva los nombres anteriores como alias.
- **Logotipo** `wwwroot/img/cp-logo.png`: recortado del original sobre negro con transparencia calculada, sin redibujar ni deformar.
- **Armazón** (`MainLayout`, `NavMenu`): menú lateral grafito de 232 px, encabezado de 64 px con migas de pan y menú de usuario (Cambiar contraseña, Usuarios, Cerrar sesión). Por debajo de 64rem, menú desplegable (`wwwroot/js/shell.js`). Componente `PageHeader.razor` nuevo.
- **Categorías y fichas** (`Categories.razor`/`.css`): árbol con buscador y menú ⋮ en escritorio; selector jerárquico en tablet y celular; editor con cabecera, menú ⋮ (Duplicar ficha, Historial de configuración), pestañas Datos/Características/Subcategorías/Vista previa, «Configuración avanzada» plegable y barra de guardado fija. Biblioteca con lista y editor. Se conserva intacta la importación desde otra categoría (Fase 1 de otra sesión).
- **Confirmación al mover:** cambiar «Pertenece a» o «Mover categoría existente» abre un diálogo con ubicación actual/nueva y consecuencias; Cancelar no guarda.
- **Editor de característica** (`FormSpecificationEditor.razor.css`) con los controles del sistema; `CharacteristicFields` separa la unidad del nombre («Garantía (meses)»).
- `form-ux.js`: nueva función `reveal` para desplazar la lista (no la página) hasta la categoría elegida.

### Decisiones a revisar
- Se omitió el botón «Cambiar categoría» de la cabecera del editor que aparece en la maqueta de escritorio: en escritorio el árbol ya está a la vista, y en tablet/celular el selector cumple esa función. Así no se duplica la acción.
- No hay etiqueta «Heredada»: el producto no tiene herencia entre principal y subcategoría. Solo «Propia» y «Biblioteca».
- Se usaron datos ficticios de la base local, no los nombres de la maqueta.

## Verificación ejecutada (anfitrión local en el scratchpad, PostgreSQL local desechable `inventariocpr_redesign_ui`)

| Comprobación | Resultado |
|---|---|
| `dotnet build` Release del proyecto | 0 advertencias, 0 errores |
| Suite completa con PostgreSQL local | 187 aprobadas, 0 fallidas, 10 omitidas (remotas) |
| Recorrido visual por estados: 16 estados (datos, selector, características, agregar de biblioteca, importar, editar característica, vista previa, menú, historial, duplicar, subcategorías, sin subcategorías, confirmar mover aquí, datos modificados, confirmar mover, biblioteca) × 320/360/390/768/1024/1440/1920 | Chromium 110/110 y WebKit 110/110 sin desbordes, solapamientos, recortes ni objetivos < 24 px; sin errores de página |
| Medición por elemento | Límites de cada elemento contra viewport y contenedor, `scrollWidth` frente a `clientWidth`, solapamientos entre textos/controles/iconos y tamaño de objetivos |
| Recorrido funcional con guardado real (crear principal, crear subcategoría, dos características, reordenar, Escape con descarte, mover aquí con cancelación y confirmación, mover por Datos, duplicar, historial, panel de importación, biblioteca, recarga y persistencia, teclado en el árbol) | Chromium 1440: 20/20; WebKit 390: 19/19; Chromium 768: 19/19 |
| Menú desplegable móvil (alto completo, bloqueo de desplazamiento, Escape devuelve el foco, enlace navega y cierra, clic fuera cierra) | 320, 390 y 768 en Chromium y WebKit: todo correcto |
| Axe (wcag2a/aa, 2.1, 2.2 AA) en Inicio, Inventario, Asignaciones y Categorías (datos, selector, subcategorías, menú, historial, biblioteca, menú móvil) | 0 violaciones en 320, 360, 390, 768, 1024, 1440 y 1920 tras las correcciones |
| Detector Impeccable sobre los archivos cambiados | Solo «overused-font: Inter», que es una elección expresa del brief |

Corregido durante la verificación: relleno perdido del formulario, botón de guardar partido en celular, leyenda oculta que ensanchaba la biblioteca, opción «Ninguna…» cortada por el `select` nativo, diálogos móviles que no llenaban la hoja, cabecera del editor duplicada en celular, contraste de texto secundario sobre la selección, nombre accesible de la pestaña Biblioteca en pantallas muy estrechas, `aria-label` prohibido en el bloque de acceso local, opciones de importación cortadas en celular, panel del menú móvil limitado a 64 px por el `backdrop-filter` del encabezado, frase «pasa a agrupar» cuando el destino ya agrupaba y nombres partidos a mitad de palabra en el árbol.

## Límites

**Verificación posterior autenticada14/12:** la prueba inicial de tres principales y nueve subcategorías encontró un bloqueo de WebKit26 y la ausencia de exportación a biblioteca (`CATEGORY_REUSE_VALIDATION_20261214.md`). **Corregidos en una fase posterior local:** popover fuera del árbol colapsable y «Guardar en biblioteca» individual/múltiple.191/0/10suite,24estados en ambos motores/seis tamaños, recuperación y foco; detalle/capturas en `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`. Pendiente de aprobación visual y sin commit/push de esa fase. Herencia automática sigue fuera de alcance. La evidencia anterior sin Identity no valida por sí sola estos casos.

- Emulación de Chromium y WebKit (Playwright); no se probó en iPhone, iPad ni Android físicos, ni con teclado virtual real.
- Sin Identity en el anfitrión de prueba (actor local); el menú de usuario autenticado se revisó en código y estilos, no en navegador con sesión.
- Inicio, Inventario, Asignaciones y las páginas de cuenta (`AccountPages.cs`) solo heredan paleta, Inter y botones; su composición queda pendiente de migrar al sistema.
- Capturas y guiones de verificación en el scratchpad de la sesión, fuera del repositorio.
