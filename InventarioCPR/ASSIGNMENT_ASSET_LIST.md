# Listado de activos en Asignaciones

## Ajuste visual aprobado — 07/12/2026

Funcionalidad y distribución visual aprobadas por el usuario el 07/12/2026 tras revisar las capturas finales WebKit 1440×900, 768×1024 y 390×844. Después autorizó expresamente la publicación autorizada por el usuario el 07/12 (commit/push a `main`); sin deploy manual ni cambios en Render, Neon, Cloudinary, Data Protection o credenciales.

- Título de 2rem, igual que Inventario. Se elimina la descripción introductoria para dar prioridad al listado. «Volver al inventario» es un enlace secundario en la cabecera, con área táctil de 44px; ajusta de fila cuando necesita espacio.
- Dos controles de navegación discretos, con subrayado de selección y `aria-pressed`, en lugar de tres botones de igual peso. Se conservan los nombres completos y todos los accesos.
- Buscador ocupa el ancho restante, con la lupa SVG compartida y Filtros al lado. Etiqueta y alcance de búsqueda accesibles; filtros desplegados en la fila siguiente, en el flujo normal, sin tapar resultados. Teclado Enter abre/cierra el disclosure nativo.
- Total, Libres y Ocupados comparten columnas iguales, altura y alineación, con cifras tabulares. Se reduce el espacio entre navegación, buscador, indicadores y listado.
- Tarjetas compartidas con Inventario; la densidad y el estiramiento por fila se aplican únicamente dentro de Asignaciones. Cabecera y datos conservan su contenido íntegro; la fila central absorbe el espacio y el pie se alinea en tablet. Sin recortes, elipsis, límites de líneas ni alturas fijas.
- Tabla de escritorio: identidad 22% y categoría 13%; fotografía, código, disponibilidad y acción con anchos compactos. Los nombres habituales ya no se evalúan solo con el fixture extremo. Textos largos crecen y ajustan línea deliberadamente.
- **Barra superior global intacta.** «Cerrar sesión» conserva su disposición actual; su consumo de espacio en teléfonos estrechos es una mejora global separada, no resuelta mediante estilos de este módulo.

### Verificación de esta revisión

Impeccable aplicado: referencias Layout, Craft floor y Polish; lectura de AGENTS/PRODUCT/DESIGN y brief; revisión visual de capturas, recorrido completo y revisión final de fuente. Detector de layout `[]`; no sustituye la revisión visual ni las mediciones internas.

Se ejecutaron **24 combinaciones**: dos conjuntos ficticios (habituales/extremos) × Chromium/WebKit 26.0 × seis resoluciones: 360×800, 390×844, 768×1024, 1024×768, 1440×900, 1920×1080. Cada conjunto tiene 54 definitivos y un borrador; PostgreSQL desechable loopback y fotografías sintéticas en memoria. No se conectó a servicios remotos.

- **400 inspecciones de tarjetas**, rectángulos internos/hijos, fragmentos de texto, solapamientos entre texto/imagen/iconos/acciones, tamaño táctil, celdas de tabla y controles. Sin incidencias detectadas; sin overflow horizontal de página ni violaciones Axe del listado. Indicadores de igual altura y pies alineados por fila comprobados. El último elemento de una fila incompleta conserva su altura intrínseca.
- Dos recorridos completos, Chromium escritorio y WebKit táctil: búsqueda, filtros, páginas anterior/siguiente, carga progresiva automática y alternativa por teclado sin IntersectionObserver, asignar/transferir/devolver con persistencia local, filtros y foco al regresar, catálogos y enlace directo. Sin errores de página.
- **12 comprobaciones adicionales** de filtros abiertos y sus límites, entrada con lupa sin solapamiento, controles de al menos 44px, búsqueda vacía/sin coincidencias, limpiar filtros y teclado del disclosure. Dos comprobaciones de regresión abrieron el expediente desde la tarjeta de Inventario. Ambos motores, sin errores de página.
- A 390×844, primer resultado aproximadamente **651→386px** respecto de la captura anterior WebKit (unos 265px menos). Con datos habituales se ven dos tarjetas completas sin desplazar. En 360px, primer resultado a386px en WebKit y422px en Chromium con scrollbar; el regreso ajusta fila en este último. Las primeras tarjetas habituales miden167–170px y la primera fila habitual de escritorio65–66px. Son medidas de fixtures locales, no un benchmark de producción.
- Build de la solución Release final: **0 errores y 0 advertencias**. No se añadieron pruebas unitarias ni se repitió la suite persistente para este ajuste de distribución; los resultados de suite/Publish inferiores corresponden a la fase funcional anterior.

WebKit nativo en Windows con perfil táctil emulado, sin afirmar prueba en iPhone físico. Teclado virtual y lector de pantalla físico no certificados. No migraciones nuevas ni cambios en Neon, Cloudinary, Data Protection, reglas de negocio o credenciales.

### Capturas finales · datos habituales

- [Computadora · Chromium 1440×900](.impeccable/review/assignment-density-normal-chromium-1440x900.png) · [WebKit](.impeccable/review/assignment-density-normal-webkit26-1440x900.png)
- [Tablet · WebKit 768×1024](.impeccable/review/assignment-density-normal-webkit26-768x1024.png) · [Chromium](.impeccable/review/assignment-density-normal-chromium-768x1024.png)
- [Celular · WebKit 390×844](.impeccable/review/assignment-density-normal-webkit26-390x844.png) · [Chromium](.impeccable/review/assignment-density-normal-chromium-390x844.png)
- Tarjetas al desplazarse: [WebKit](.impeccable/review/assignment-density-normal-webkit26-mobile-cards.png) · [Chromium](.impeccable/review/assignment-density-normal-chromium-mobile-cards.png)

El mismo conjunto de ocho capturas con textos extremos usa el prefijo `assignment-density-extreme-`, en el mismo directorio. Se conservan las capturas previas `assignment-list-*` para comparar. Todas son capturas locales reales de navegador, sin retoque y en píxeles CSS, ignoradas por Git. Scripts externos: `inventory-cards-20261204/assign-list.cjs` y `density-controls.cjs`; evidencia `assignment-density-{normal,extreme}.result.json` y `density-controls.result.json`. No incluir cookies o autenticación privada en la entrega.

## Uso

- **Asignaciones → Activos** muestra la primera página de activos definitivos sin buscar. La tabla de escritorio usa Anterior/Siguiente. En móvil y tablet estrecha, las tarjetas cargan la página siguiente al acercarse al botón **Cargar más activos**. El botón también funciona con teclado y lleva el foco al primer resultado añadido.
- **Buscar activo** actualiza el resultado tras 300 ms y cancela la consulta anterior. Busca por código, nombre, categoría, propietaria, usuaria o responsable de la custodia vigente. Borrar solo el texto conserva los filtros.
- **Filtros** permite combinar categoría, propietaria y disponibilidad. Los contadores responden a búsqueda, categoría y propietaria; filtrar por disponibilidad no altera el desglose Total = Libres + Ocupados. Los valores se consultan en PostgreSQL.
- **Asignar activo** y **Gestionar asignación** abren el flujo existente. Al volver se conserva el estado del listado y se consulta nuevamente el tramo visible; se actualizan responsable, disponibilidad y totales. Se recupera la posición y el foco del activo si sigue visible, o el foco del buscador si la operación lo sacó del filtro. El enlace `?equipo=…` y los catálogos siguen disponibles.

## Implementación y evidencia local anterior al ajuste visual

Se reutiliza `InventoryService.ListAsync` con búsqueda ampliada opcional, el filtro de definitivos y páginas de 25 filas, ordenadas por código. Los conteos y las filas de cada consulta usan la transacción de lectura existente. El control móvil añade páginas bajo demanda y solo se solicita la miniatura de la página consultada; las imágenes usan carga diferida. Inventario y Asignaciones comparten la tarjeta móvil, el componente de miniatura y la etiqueta de estado de la tarjeta. No se repiten servicios ni lógica de asignación.

Chromium y WebKit 26.0 en entorno local con PostgreSQL desechable y 54 activos ficticios definitivos más un borrador. Se verificaron 12 combinaciones de motor y tamaño (360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080). Las 200 tarjetas medidas en las vistas estrechas incluyeron textos extensos; no se detectó desbordamiento interno, solapamiento ni violaciones Axe en el listado. Se recorrió la asignación, transferencia y devolución en ambos motores, incluido toque en perfil móvil, foco al volver, filtros conservados, catálogos, enlace directo y carga automática/manual. Se usó WebKit en Windows, no un iPhone físico. La revisión independiente de Impeccable aprobó el resultado tras los ajustes de densidad, recuperación de errores y foco.

Suite Release local: 126 aprobadas, 0 fallidas y 10 remotas omitidas. Build Release sin advertencias; Publish Release local correcto. Sin migración nueva ni cambios a Neon, Cloudinary, Data Protection o credenciales. Sin commit ni push.

- [Computadora · Chromium, 1440×900](.impeccable/review/assignment-list-chromium-1440x900.png)
- [Tablet · WebKit, 768×1024](.impeccable/review/assignment-list-webkit26-768x1024.png)
- [Celular · WebKit, 390×844](.impeccable/review/assignment-list-webkit26-390x844.png) · [Tarjetas al desplazarse](.impeccable/review/assignment-list-webkit26-mobile-cards.png)

Capturas ignoradas por Git. Guion y resultado de navegador en el directorio temporal `inventory-cards-20261204` (`assign-list.cjs`, `assignment-list.result.json`); excluir el estado privado de autenticación.
