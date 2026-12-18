# Panel «Columnas» de Inventario — 18/12/2026

Estado: **en GitHub (`main`)**. El usuario vio las capturas y autorizó subirlo el 18/12/2026 («Sí, subilo»). Sin publicar en Render; sin Neon, servicios remotos ni cambios de base de datos.

## Pedido

El usuario envió una foto del panel que quiere al pulsar «Columnas»: lateral derecho a todo el alto, página oscurecida detrás, título «Columnas visibles», cierre × en un cuadro con borde, aclaración «Código, activo y serie siempre visibles.», casillas moradas y un botón morado «Aplicar» a todo el ancho. El panel anterior era una tarjeta pequeña pegada al botón, que cambiaba la tabla con cada casilla.

## Cambios

- `TechnicalFormPreview.razor`: mismo popover nativo `#inventory-columns`, ahora con cabecera (`h2` + cierre), cuerpo desplazable con las casillas y pie con «Aplicar». El cierre lleva `autofocus`, así el foco entra al panel al abrir en Chrome y en Safari.
- `TechnicalFormPreview.Filters.cs`: las casillas editan un borrador (`columnDraft`). «Aplicar» lo copia a la tabla y guarda en la cuenta con el `SaveColumns` existente; ×, Escape o clic fuera lo descartan. Al cambiar de categoría o vista el borrador se borra.
- `TechnicalFormPreview.razor.css`: panel fijo a la derecha, `min(26rem, 100vw)` de ancho y `100dvh` de alto, fondo `--ds-scrim`, sombra `--ds-shadow-lg`, entrada corta desde la derecha (sin animación con «reducir movimiento»). En celular ocupa todo el ancho, sin borde ni radio.
- `TechnicalFormPreview.razor.js`: se quitó el cálculo de posición junto al botón (`ffd5d91`), que ya no aplica. Al cerrar, si el foco quedó en ningún lado, vuelve a «Columnas».

## Verificación (servidor local con datos ficticios, PostgreSQL local)

- Medición por elemento en 360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080, en Chrome y WebKit 26 (12 combinaciones): panel dentro de la pantalla y a todo el alto, ningún hijo fuera del panel, sin recortes ni elipsis, objetivos ≥ 40 px, «Aplicar» visible, Axe sin infracciones, sin scroll horizontal ni errores. **0 defectos.**
- Recorrido en Chrome y WebKit 26 a 1328×635 y 390×844 (13 comprobaciones cada uno, 52 en total, todas correctas): marcar no cambia la tabla; × y Escape cierran y descartan; al reabrir vuelve lo vigente; «Aplicar» cierra, cambia la tabla o las tarjetas y se conserva al recargar; el foco vuelve a «Columnas»; «Aplicar» se alcanza con Tab.
- Antes de la corrección del foco, WebKit dejaba el foco fuera al cerrar y Tab no entraba al panel; corregido y repetido.
- Suite completa: 209 correctas, 0 con error, 10 omitidas. Detector Impeccable: sin hallazgos nuevos (solo notas previas de tamaños de letra en otras líneas).
- Capturas: `.impeccable/review/columns-antes-*` y `columns-final-*`.

## Límites

- WebKit 26 de Playwright en Windows, no un iPhone o iPad físicos.
- En WebKit, el cierre muestra su anillo de foco al abrir también con el ratón; es el comportamiento del navegador con `autofocus`.
