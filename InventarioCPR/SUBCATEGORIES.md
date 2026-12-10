# Categorías y subcategorías

Pedido del usuario del 10/12/2026 («el sistema tiene que tener categorías y subcategorías») y diseño aprobado el mismo día («Sí, implementar»). **Implementado y verificado en local; migración `20261210151642_CategoryParents` aplicada en Neon `test-migracion-inicial` el 10/12/2026** con autorización del usuario («Sí, aplicar en Neon»). No repetirla. Publicación a `main` autorizada por el usuario el 10/12 («Sí, súbelo»), sin deploy manual ni cambios Render/Cloudinary/DP/credenciales; el push puede activar el Auto-Deploy existente.

## Regla (RN-130)

- Hay como máximo dos niveles: categoría principal › subcategoría. Ejemplo: Muebles › Sillas; Equipo de computación › Laptops.
- La ficha, los activos, los códigos, las fotos y el historial pertenecen siempre a la categoría donde está el activo. Las categorías actuales conservan todo y pueden colocarse dentro de una principal sin cambiar ningún activo.
- Una principal con subcategorías **solo agrupa**: al registrar o reclasificar hay que elegir una subcategoría. Una categoría sin subcategorías se usa directamente, como antes.
- Una categoría que ya tiene activos o borradores propios no puede recibir subcategorías. Se crea una principal nueva y se mueve la existente dentro.
- El nombre es único entre las principales y, por separado, dentro de cada principal (Muebles › Otros y Equipos › Otros son válidos). Máximo 100 caracteres, el límite real de la columna (antes el formulario aceptaba 120 y fallaba al guardar).
- Desactivar una principal impide altas nuevas en sus subcategorías; los activos existentes siguen editables.
- Prefijo de código automático: subcategoría, luego principal, luego general. No se renumera nada.
- El sistema no agrupa nada por su cuenta: el usuario decide cada grupo.
- Fuera de alcance: vincular un cargador con su laptop (RN-018 sigue propuesta). Un cargador es un activo propio con código, foto y responsable.

## Datos y servidor

- `equipment_categories.ParentId` opcional, FK `Restrict` a la misma tabla, comprobación de que no sea ella misma, índice único de `Name` solo para principales y otro de (`ParentId`, `Name`). Ninguna fila cambia al migrar. SQL revisado: `Infrastructure/Persistence/Migrations/CategoryParents.review.sql` (repetible). El retroceso se niega si ya hay subcategorías.
- `CategoryService.SaveCategoryAsync` valida el padre bajo el bloqueo del catálogo y bloquea su fila; el registro de activos bloquea la misma fila. Así una alta y una primera subcategoría simultáneas no pueden dejar un activo en un grupo.
- `RegistrationService` y `Reclassification` rechazan categorías que agrupan. Un borrador antiguo que solo guarda el nombre usa la única coincidencia; si hay varias pide elegir, nunca adivina.
- El filtro por una principal incluye a todas sus subcategorías; la búsqueda también mira el nombre de la principal.

## Pantallas

- **Categorías:** lista agrupada, «Nueva subcategoría», campo «Pertenece a», y en cada principal la sección «Subcategorías» con Agregar y «Mover aquí una categoría que ya existe». En escritorio la lista se desplaza junto al formulario.
- **Registro completo y rápido:** Categoría y, solo si corresponde, Subcategoría. Guardar o avanzar sin elegirla muestra el error junto al campo, sin perder datos.
- **Filtros** de Inventario y Asignaciones y destino de reclasificación: opciones agrupadas (`CategoryOptions.razor`). Tabla, tarjetas y expediente muestran «Principal › Subcategoría».

## Verificación local, 10/12/2026

- Build Release 0 errores/0 advertencias. Suite con PostgreSQL local: **136 aprobadas / 0 fallidas / 10 remotas omitidas**; nueve pruebas nuevas en `SubcategoryTests` (mover con activos, dos niveles, grupos sin activos, nombres repetidos, borradores antiguos, desactivación, prefijos, concurrencia, migración repetible y retroceso protegido).
- Navegador real con datos ficticios locales, Chromium y WebKit 26: nueve pasos del recorrido en cada motor (crear, agregar dos subcategorías, rechazar repetida, mover con 53 activos, mover desde «Pertenece a», filtrar, registrar, guardar y reabrir). Registro rápido y reclasificación hacia una subcategoría comprobados además en Chromium a 390 px.
- 144 comprobaciones (seis vistas × seis tamaños × dos motores × datos normales y extremos): Axe 0, sin desplazamiento horizontal de página y sin errores de página. La única alerta restante es falsa: un rótulo dentro de la lista desplazable, oculto por su propio desplazamiento.
- Corregido de paso: en WebKit los selectores del registro cortaban la parte inferior del texto, y los nombres muy largos sin espacios desbordaban Categorías y el expediente.
- Capturas locales ignoradas por Git: `.impeccable/review/subcat-*`. No se probó en un iPhone físico, ni con Neon, Cloudinary o Render.

## Migración en Neon, 10/12/2026

- Destino comprobado antes de escribir: rama `br-flat-smoke-b4kdmosq`, endpoint `ep-raspy-dream-b476uukh`, base `neondb`, TLS VerifyFull; única pendiente, esta migración.
- Comparación de huellas de las 44 tablas (42 `public` + 2 `security`, 1655 filas, 23 categorías, 94 activos) antes y después: **idénticas**, salvo la fila nueva de `__EFMigrationsHistory` (8→9). Cero pendientes, modelo igual, restricciones válidas, ningún trigger deshabilitado y ninguna categoría agrupada.
- No se crearon datos de prueba ni se tocaron production, Cloudinary, Data Protection, credenciales o Render. Las pantallas nuevas no se recorrieron contra Neon.
