# Categorías y subcategorías

Prueba posterior14/12 de tres principales y nueve hijas creada desde la interfaz local: `CATEGORY_REUSE_VALIDATION_20261214.md`. Padres y persistencia correctos. Cada hija conserva una ficha independiente; no hay herencia automática. El bloqueo móvil detectado se diagnosticó y corrigió después (popover fuera del árbol colapsable); nueva exportación a biblioteca y validación Chromium/WebKit26/seis tamaños en `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`. Fase local sin publicar, pendiente de aprobación visual.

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
- **Registro completo y rápido, y filtros de Inventario y Asignaciones:** un solo selector jerárquico, `Components/Categories/CategoryPicker.razor` (ver «Selector jerárquico»).
- **Destino de reclasificación:** sigue con opciones agrupadas (`CategoryOptions.razor`). Tabla, tarjetas y expediente muestran «Principal › Subcategoría».

## Verificación local, 10/12/2026

- Build Release 0 errores/0 advertencias. Suite con PostgreSQL local: **136 aprobadas / 0 fallidas / 10 remotas omitidas**; nueve pruebas nuevas en `SubcategoryTests` (mover con activos, dos niveles, grupos sin activos, nombres repetidos, borradores antiguos, desactivación, prefijos, concurrencia, migración repetible y retroceso protegido).
- Navegador real con datos ficticios locales, Chromium y WebKit 26: nueve pasos del recorrido en cada motor (crear, agregar dos subcategorías, rechazar repetida, mover con 53 activos, mover desde «Pertenece a», filtrar, registrar, guardar y reabrir). Registro rápido y reclasificación hacia una subcategoría comprobados además en Chromium a 390 px.
- 144 comprobaciones (seis vistas × seis tamaños × dos motores × datos normales y extremos): Axe 0, sin desplazamiento horizontal de página y sin errores de página. La única alerta restante es falsa: un rótulo dentro de la lista desplazable, oculto por su propio desplazamiento.
- Corregido de paso: en WebKit los selectores del registro cortaban la parte inferior del texto, y los nombres muy largos sin espacios desbordaban Categorías y el expediente.
- Capturas locales ignoradas por Git: `.impeccable/review/subcat-*`. No se probó en un iPhone físico, ni con Neon, Cloudinary o Render.

## Expandir y contraer, 10/12/2026

- Las principales empiezan contraídas. Un botón aparte, con flecha, abre o cierra sus subcategorías; tocar el nombre sigue abriendo la ficha.
- La búsqueda abre sola los grupos que coinciden. Si coincide la principal se ven todas sus subcategorías; si coincide una subcategoría, solo esa. Al borrar la búsqueda cada grupo vuelve a como estaba.
- El grupo de la categoría seleccionada permanece abierto y su botón lo indica. Crear o mover dentro de un grupo lo deja abierto.
- El conteo de una principal suma activos y borradores de sus subcategorías. Comprobado contra la base y contra el total de Inventario con «Todo en Equipo de computación» (53). El filtro agrupado y las fichas configurables no cambiaron.
- Accesible por teclado (Tab, Enter, espacio) con `aria-expanded` y objetivo de 44 px.
- Verificación con datos ficticios locales: ocho pasos en Chromium y en WebKit 26, y 96 comprobaciones (cuatro vistas × seis tamaños × dos motores × datos normales y extremos) con 0 defectos por elemento, Axe 0, sin desplazamiento horizontal ni errores de página. La medición descarta el texto que la propia lista desplazable oculta, que antes daba falsas alertas. Capturas `.impeccable/review/expand-*`. Sin iPhone físico.

## Candado en la base e historial, 10/12/2026

Migración aditiva `20261210172516_OperationalReadiness`, SQL en `Infrastructure/Persistence/Migrations/OperationalReadiness.review.sql`. **Aplicada el 10/12/2026 en Neon `test-migracion-inicial`** con autorización («Sí, actualizar pruebas»): 44 tablas y 1656 filas conservadas. Las 14 revisiones anteriores quedaron sin clasificación inventada. No repetirla.

- PostgreSQL rechaza ciclos, terceros niveles, activos en una categoría que agrupa y subcategorías en una con activos. Los cambios de jerarquía se hacen de a uno, así dos movimientos simultáneos no pueden formar un ciclo.
- Si al migrar hubiera un conflicto previo, la migración se detiene sin cambiar nada. No renumera, agrupa ni corrige por su cuenta.
- `asset_characteristic_revisions` guarda `MainCategoryName` y `CategoryName`. Las completa la base al insertar y no se pueden modificar. Las revisiones anteriores quedan vacías: la pantalla las reconstruye solo desde movimientos auditados; si no alcanzan, dice «Clasificación anterior no registrada».
- El retroceso se niega si la base es de producción o si ya hay clasificaciones guardadas.
- Pruebas: `CategoryIntegrityTests` y `SubcategoryTests`, con escrituras directas, concurrencia y actualización desde la versión anterior.

## Migración en Neon, 10/12/2026

- Destino comprobado antes de escribir: rama `br-flat-smoke-b4kdmosq`, endpoint `ep-raspy-dream-b476uukh`, base `neondb`, TLS VerifyFull; única pendiente, esta migración.
- Comparación de huellas de las 44 tablas (42 `public` + 2 `security`, 1655 filas, 23 categorías, 94 activos) antes y después: **idénticas**, salvo la fila nueva de `__EFMigrationsHistory` (8→9). Cero pendientes, modelo igual, restricciones válidas, ningún trigger deshabilitado y ninguna categoría agrupada.
- No se crearon datos de prueba ni se tocaron production, Cloudinary, Data Protection, credenciales o Render. Las pantallas nuevas no se recorrieron contra Neon.

## Selector jerárquico, 11–14/12/2026 — local, sin commit

Aprobado por el usuario («APRUEBO el plan exclusivamente de la Fase B»). Un mismo componente, `CategoryPicker`, en Inventario, Asignaciones y Registro. Sin cambios de servidor, base ni migraciones: el filtro ya aceptaba principal o subcategoría.

- **Cerrado:** parece un campo más (44 px) y muestra la ruta elegida, «Muebles › Sillas». En los filtros, una ✕ quita el filtro.
- **Abierto:** búsqueda mientras se escribe, sin tildes ni mayúsculas, y la lista de principales contraídas con su flecha para abrirlas. En celular sale desde abajo con título y botón para cerrar.
- **Filtros:** «Todas las categorías», «Todo en Muebles» (principal con sus subcategorías) o una subcategoría. Las inactivas aparecen marcadas «Inactiva» para consultar lo que ya existe.
- **Registro:** solo categorías finales y activas; una principal con subcategorías solo se abre, no se elige. Nunca se elige nada solo: empieza en «Seleccione una categoría». Al elegir se carga la ficha configurable; volver a elegir la misma no borra lo escrito. Un borrador en una categoría inactiva la conserva, y en un definitivo la categoría sigue bloqueada.
- **Teclado:** flechas, Inicio/Fin, derecha/izquierda para abrir o cerrar, Enter elige, Escape cierra y el foco vuelve al botón. Enter en la búsqueda nunca elige.
- **Sin JavaScript** el selector abre, busca, elige y cierra igual (ventana nativa del navegador); solo se pierden los atajos de teclado.
- Comprobado con datos ficticios locales, Chromium y WebKit 26: recorridos de Inventario, Asignaciones y Registro (guardar y reabrir, borrador inactivo, definitivo bloqueado, sin script) y 168 mediciones (siete vistas × seis tamaños × dos motores × datos normales y extremos) con 0 defectos por elemento, Axe 0, sin desplazamiento horizontal ni errores de página. Suite **184 aprobadas / 0 fallidas / 10 remotas omitidas** (`CategoryPickerTests` nuevas). Detector Impeccable sin hallazgos.
- Corregido durante la prueba: en WebKit, Escape también cerraba el formulario de registro; nombres largos se salían del botón; el foco no volvía al selector. En Asignaciones los filtros pasan a una columna en celular.
- 14/12, durante la Fase 1 de reutilización (`FORM_IMPORT.md`): en WebKit 26 el panel que se abre hacia arriba no limitaba su altura y su parte superior salía de la pantalla (1024×768). Ahora, si al abrirse no cabe, su altura se ajusta al espacio disponible. Recorridos del selector repetidos en ambos motores tras el cambio.
- Capturas locales ignoradas por Git: `.impeccable/review/picker-*`. No se probó en un iPhone físico ni contra Neon, Cloudinary o Render.
- Pendiente aparte, sin tocar: protección ante desconexiones (`CONNECTION_INTERRUPTIONS.md`).
