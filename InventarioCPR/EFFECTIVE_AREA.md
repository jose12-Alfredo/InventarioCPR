# Área efectiva única

Decisión del usuario del 07/12/2026: la interfaz muestra una sola **Área** por activo. Sustituye la separación anterior entre «área del activo» y «área de la persona» (RN-119 anterior). Tras revisar los resultados, el usuario autorizó el 07/12 el commit y push a `main` («Si, subi los cambios»). Sin deploy manual ni cambios en Render, Neon, Cloudinary, Data Protection o credenciales; el push puede activar el Auto-Deploy existente.

## Regla (RN-119 vigente)

- **Activo ocupado:** su área es el área actual de su responsable principal. Si la persona no tiene área, el activo figura «Sin área». En custodia compartida cuenta el custodio principal.
- **Activo libre:** su área es la registrada en el propio activo, opcional.
- **Asignar o transferir:** el activo toma el área del responsable. El formulario ya no pide un área.
- **Cambio de área de una persona:** sus activos asignados muestran la nueva área de inmediato. No se escribe en los activos ni cambia su revisión, así que nadie con un formulario abierto pierde su trabajo.
- **Devolver:** el activo queda **sin área** (opción B elegida por el usuario). El valor anterior queda en la auditoría de la devolución.
- **Cambiar el área de un activo:** solo mientras está libre. Con el activo ocupado, el servidor lo rechaza y la interfaz indica editar el área de la persona o transferir el activo.
- Empresa propietaria, empresa usuaria, sede y ubicación física siguen independientes.

## Implementación

No hay migración ni cambios de esquema. Se reutilizan `staff_members.AreaId` y `equipment.OwnerAreaId`; este último solo se considera mientras el activo está libre.

- `AssignmentSummary.Area` / `AreaId` calculan el área efectiva; `WorkerAreaId` se lee de la custodia vigente.
- `InventoryService.ListAsync`: el filtro `InventoryScope.AreaId` y la columna `EquipmentRow.Area` usan el área efectiva. La consulta es: custodia activa con el área de la persona, o activo sin custodia activa con su área propia.
- `AssignmentService`: `ClassifyAsync` rechaza cambiar el área si hay custodia activa (campo `area`). La asignación conjunta rechaza un área distinta a la guardada. La devolución pone el área del activo a nulo dentro de la misma transacción auditada.
- `DirectoryEntry.AssignedAssets` informa cuántos activos tiene asignados una persona. Los editores de persona avisan que esos activos mostrarán el área que se guarde.

## Historial y reportes

- Cada custodia conserva `WorkerAreaId`/`WorkerAreaName` del momento de la entrega; no se reescriben (RN-010, RN-011 y RN-015).
- La columna histórica `OwnerAreaName` de custodias anteriores se conserva en la base y en la auditoría, pero el historial visible muestra solo «Área» (la de la entrega).
- Reportes de estado actual: área efectiva. Reportes por fecha: área de cada custodia. Un cambio de área de una persona a mitad de una custodia consta hoy solo en la auditoría del catálogo; una tabla de historial de áreas por persona se añadiría únicamente si se piden esos reportes.

## Interfaz

- Panel «Asignación actual»: una fila **Área**. Si está ocupado, se indica «Según el responsable» y no se ofrece «Cambiar».
- Asignaciones: se retira el selector de área del formulario de asignar/transferir. «Cambiar solo empresa o área» solo ofrece área con el activo libre. La devolución advierte que el activo quedará sin área.
- Historial: «Área: …» de cada entrega; se retira «Área del activo» de cada periodo.
- Inventario: filtro y columna/tarjeta **Área** con el valor efectivo.

## Datos existentes

No se modifican datos. Los activos que hoy están ocupados y tienen un área propia distinta de la de su responsable pasarán a mostrar el área de la persona. Contarlos en Neon requiere una consulta de solo lectura con autorización aparte.

## Verificación

- Build Release: 0 errores, 0 advertencias. Detector Impeccable `[]` sobre los componentes modificados.
- Suite sin PostgreSQL: 61 correctas, 0 fallidas, 76 omitidas de 137.
- Pruebas reescritas/añadidas: `AssignmentTests.EffectiveAreaFollowsCustodianTransfersPersonChangesAndReturnLeavesNoArea` (asignar, transferir, cambio de área de la persona sin escribir el activo, historial intacto, devolución sin área, filtros y contador de activos asignados), `IndependentCompaniesSingleEffectiveArea…`, `CompanyScopedCounts…` y cuatro de `ContextualAssignmentTests`.
- Suite completa con PostgreSQL 17.4 local (loopback): **127 correctas, 0 fallidas, 10 omitidas** (las remotas de Neon/Cloudinary). Una prueba anterior (`AssetContextEditingTests.OccupiedAssetLocationAndClassificationChanges…`) cambiaba el área con el activo ocupado; ahora espera el rechazo y luego clasifica conservando el área. Sin bases de prueba sobrantes.
- PostgreSQL local nuevo: binarios oficiales EDB 17.4 en `%USERPROFILE%\InventarioCPR-dev` (fuera de `%LOCALAPPDATA%` y de Temp: la virtualización MSIX redirigía `AppData\Local` y la limpieza de Temp dañó el clúster anterior). Clúster `pgdata` solo en `127.0.0.1:55443`, sin datos reales.
- Navegador, anfitrión local con datos sintéticos (`https://localhost:7495`, PostgreSQL loopback, sin Neon/Cloudinary): **12 combinaciones** Chromium y WebKit 26 nativo × 360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080. En cada una: panel ocupado con una sola «Área» («Contabilidad · Según el responsable», sin «Cambiar»); formulario de asignar sin selector de área; filtro y columna/tarjeta «Área» de Inventario con el valor efectivo. Medición por elemento (desbordamiento, recorte, solapamiento texto/acciones, objetivos de 44 px) con los `<details>` abiertos, Axe y overflow de página: **0 defectos, 0 violaciones, 0 overflow**.
- Recorrido funcional en ambos motores (Chromium escritorio 1440×900, WebKit 26 perfil iPhone 13): asignar → área de la persona; devolver → aviso y «Sin área»; clasificar libre → área elegida; ocupado → «Cambiar solo empresa» sin selector de área; editor de persona → «Tiene 2 activos asignados…». La auditoría registra `Assign`/`Return`/`Classification` y la devolución guarda `"OwnerAreaId":null`. 0 errores de página.
- Corrección de un defecto previo detectado por Axe: la sección «Asignación actual» repetía el nombre de región del panel (`landmark-unique`); ahora usa `aria-labelledby` con el título del activo.
- Límites del arnés: la barra de confirmación móvil es `position:sticky` por diseño (fondo opaco, contenido alcanzable al desplazar); los elementos que pasan por detrás no se cuentan como solapamiento. Capturas en `.impeccable/review/area-*` (ignoradas por git). Emulación, no iPhone físico.
- **Hallazgo previo, fuera de este cambio:** la tabla de escritorio de Inventario (1440 y 1920) recorta con elipsis nombre, código, empresas y la etiqueta de condición (`TechnicalFormPreview.razor.css`, ya en `HEAD`), contrario a la regla de contención. La columna «Área» modificada muestra todos sus valores completos. Corregido y publicado después: ver `INVENTORY_TABLE_CONTAINMENT.md`.
