# Tabla de Inventario sin recortes — 07/12/2026

## Estado y alcance

El usuario pidió el 07/12 que la tabla de Inventario muestre todo completo. **Publicación a `main` autorizada por el usuario el 07/12 («Sí, súbelo»), sin deploy manual ni cambios Render/Neon/Cloudinary/DP/credenciales; el push puede activar el Auto-Deploy existente.** Solo CSS de presentación: sin reglas de negocio, servicios, migraciones, Neon, Cloudinary, Data Protection, credenciales ni Render.

## Causa

- En la tabla de escritorio (contenedor de más de 61,99rem, es decir 1440 y 1920 px), código, nombre, línea de modelo y «Prop.: … · Uso: …» usaban `overflow:hidden` + `text-overflow:ellipsis` + `white-space:nowrap`. La información se cortaba con «…», en contra de la regla permanente de contención de `AGENTS.md`.
- La etiqueta de condición (`.inventory-workbench__condition`) tenía la misma regla. Las tarjetas intentaban anularla con un selector de igual especificidad que perdía por el orden de carga de los estilos, así que en celular y tablet también se cortaban condiciones largas («Requiere revisión preven…»). El expediente sí la anulaba.

## Corrección

`Components/Inventory/TechnicalFormPreview.razor.css`:

- Código, nombre y líneas secundarias envuelven con `overflow-wrap:anywhere`. El bloque del activo usa una columna `minmax(0,1fr)`.
- La etiqueta de condición envuelve con `min-width:0`; el punto se alinea con la primera línea (`calc((1lh - .4rem) / 2)`). El radio pasa de 999px a .75rem: en una línea se ve igual (píldora) y en varias no se come el texto.
- Categoría, Área y Responsable se muestran como bloque para usar su propio interlineado (1.3): al envolver, las líneas quedan juntas en vez de heredar el de la celda.
- Se retiraron las anulaciones redundantes de tarjetas (`InventoryAssetCard.razor.css`) y expediente. Se conservan las nueve columnas, sus anchos, la tabla de escritorio, las tarjetas y la identidad CPR. Las filas crecen según su contenido.
- Quedan `nowrap` solo en etiquetas fijas y cortas («Ver expediente» y pestañas del expediente), que no ocultan datos; la medición lo confirma.

## Verificación

Anfitrión local con datos sintéticos (`https://localhost:7495`, PostgreSQL loopback, sin Neon/Cloudinary). Chromium y WebKit 26 nativo, en 360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080, con datos normales y extremos (palabras de 95–190 caracteres sin espacios, empresas, áreas y responsables muy largos).

Por celda de tabla y por tarjeta se midió: texto recortado (`scrollWidth > clientWidth`), elipsis o límites de línea activos, texto fuera de su celda o tarjeta, solapamientos entre textos, scroll horizontal de la tabla, overflow de página y Axe. También la identidad del expediente.

| | Antes (datos extremos) | Después (extremos) | Después (normales) |
|---|---|---|---|
| Tabla 1440 | 242 defectos | 0 | 0 |
| Tabla 1920 | 231 defectos | 0 | 0 |
| Tarjetas 360–1024 | 27–29 por tamaño (condición) | 0 | 0 |
| Expediente | 0 | 0 | 0 |
| Axe / overflow / scroll de tabla | 0 / no / no | 0 / no / no | 0 / no / no |

Igual en ambos motores. Build Release 0 errores/0 advertencias; detector Impeccable `[]`. Capturas revisadas en `.impeccable/review/table-*` (ignoradas por git), incluida la de antes con datos normales. Emulación, no dispositivo físico.

Efecto en la tabla con datos normales a 1440: las filas habituales siguen en 75 px; crecen solo las que tienen textos largos (por ejemplo, una condición de 52 caracteres ocupa cinco líneas en su columna).
