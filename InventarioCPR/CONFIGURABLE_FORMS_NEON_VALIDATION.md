# Fichas configurables — validación real, 30/11/2026

## Resultado y alcance

**Migración aplicada únicamente a `test-migracion-inicial`; validación aprobada.** Suite Release **107 aprobadas / 0 fallidas / 0 omitidas**. Navegador **132 comprobaciones de estado/viewport**, **42 comprobaciones funcionales**, Axe **0**, desbordamiento horizontal **0**, errores de página **0**.

Se usó HTTPS local `localhost:7467` con **Neon y Cloudinary reales**, no un despliegue Render. La autorización posterior permitió exclusivamente `20261130165025_ConfigurableCategoryForms` y fixtures/pruebas en la rama aislada. No hubo commit, push, despliegue, cambios de production, credenciales, roles ni llaves Data Protection. Los fixtures se conservan; no constituyen categorías o inventario empresarial confirmado.

## Preflight, respaldo y aplicación

- Rama remota comprobada: **`br-flat-smoke-b4kdmosq`**; endpoint **`ep-raspy-dream-b476uukh`**; base `neondb`; TLS `VerifyFull`; PostgreSQL 18.7.
- Cinco migraciones anteriores exactas; única pendiente autorizada `20261130165025_ConfigurableCategoryForms`. Identity/DP sin pendientes; modelo EF sin diferencias. Tablas nuevas ausentes y ninguna colisión `builtin_*`.
- SQL revisado igual a EF. SHA-256: **`6D63870F1C9BD2A32A75BDEA2166BF7EFB6E6C820D82A90E4DA4BEB47B11331D`**.
- Respaldo lógico privado: **40 tablas, 866 filas y 3 secuencias**. SHA-256: **`570BA167D2378E2186FC8F80E7C06AF58474B4707B4FE11000BF09313CE09C1A`**.
- Recuperación en base local desechable PostgreSQL 17: filas/secuencias/constraints/índices/triggers comprobados. Se normalizó la representación NOT NULL entre PG18/17 y offsets UTC; los triggers USER se deshabilitaron exclusivamente durante la importación local, se rehabilitaron y comprobaron. No se deshabilitaron en Neon. La base de recuperación se eliminó. Esto acredita recuperación lógica ensayada, no PITR, roles/grants o copia física.
- Aplicación transaccional con bloqueo SHARE de las tablas anteriores, `lock_timeout=5s`, `statement_timeout=90s` y comprobación de ausencia de drift antes de ejecutar. Resultado: **42 tablas** y **4 triggers nuevos** habilitados; **cero migraciones pendientes**.
- El backfill incrementó cada revisión de categoría anterior en uno y agregó configuración explícita/biblioteca. Conservó filas previas de definiciones, activos, técnica, fotografías, Identity y DP. No se reescribió la migración DynamicAssetCategories ni su designer/SQL.

**No repetir la aplicación.** Otro destino requiere comprobación y autorización propias. Down no es un procedimiento de reversión destructiva autorizado.

## Flujos reales comprobados

1. Categoría ficticia vacía; preview sin campos. Marca, Modelo y Pantalla decimal obligatoria, unidad pulgadas y límites 5–40, configurados desde UI. Registro rápido mostró exactamente esos tres controles; borrador, foto obligatoria, subida real y finalización.
2. Adición desde UI de los ocho tipos simples y de Serie/CPU/RAM/Almacenamiento/SO. Reordenamiento; biblioteca de texto Tono y grupo reutilizable Baterías; grupo normal Garantía. Sin recompilar o migrar para configurar cada ficha.
3. Captura y reapertura: texto, decimal, entero, fecha, Sí/No, selección única/múltiple; CPU con fabricante/modelo; **16 GB, dos módulos de 8 GB**, SSD 512 GB y HDD 1 TB; SO; dos baterías con capacidad/serie y una garantía con fecha. El grupo normal solo permite una ocurrencia.
4. Desactivación de CPU/RAM/discos/SO y edición de Serie: esos controles desaparecen de captura; permanecen metadatos, módulos/discos y una sola revisión técnica del fixture UI. Historia especializada y valores agrupados consultables.
5. Duplicación A→B: configuración/orden/requisitos/grupos copiados, **cero activos y valores copiados** al duplicar. Posteriormente se reclasificó explícitamente un activo a B, por lo que su estado final sí tiene un activo.
6. Tono v1 con longitud 30 → v2 con longitud 8; aplicada solo en A. B conserva v1. Un valor previo más largo permaneció y permitió corregir únicamente el nombre sin bloqueo retroactivo; luego quedó conservado en la historia de origen al reclasificar.
7. Propietaria/usuaria/área independientes; asignación individual; reclasificación configurada a B preservando **el ID exacto de custodia activa**, código y foto; transferencia compartida de oficina y devolución. Dos periodos auditados; final Libre. Filtro empresa/categoría: **Total=1, Libres=1, Ocupados=0**.
8. Informática anterior: reapertura del formulario y CPU avanzada/RAM 32 GB, **sin guardar**. Dos borradores anteriores reabiertos sin guardar ni finalizar. Consulta sin administración; foto privada anónima rechazada; visor `contain`, Escape anidado, teclado/foco visible y toque sintetizado Chromium.

## Suite, UI e Impeccable

`dotnet test InventarioCPR.slnx -c Release` con cuatro opt-ins loopback y cuatro Neon autorizados: **107/0/0**, duración informada 1m27s. `INVENTARIOCPR_VALIDATION_PHOTO_FOLDER` apuntó a `inventariocpr-pruebas/fichas-configurables-20261130`. Las pruebas persistentes dejaron dos regresiones ficticias adicionales con su foto, sin omitir requisitos. No fue necesario cambiar la lógica de aplicación para completar las pruebas remotas.

| Fase | Comprobaciones responsive |
|---|---:|
| Categoría vacía, tres campos, alta | 18 |
| Biblioteca, ocho tipos y grupos | 24 |
| Captura y expediente | 18 |
| Bloques ocultos e historia | 18 |
| Duplicación | 6 |
| Versiones por categoría | 12 |
| Clasificación y asignación | 6 |
| Reclasificación | 6 |
| Transferencia/devolución/filtros | 12 |
| Informática anterior y compatibilidad | 6 |
| Recaptura de biblioteca corregida | 6 |
| **Total único** | **132** |

Cada estado usa 360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080. Los intentos fallidos del harness no se cuentan como pasadas adicionales. Se corrigieron esperas de render/opciones, selectores de hijos de grupo y comparación numérica de `32.000`; se retomaron checkpoints sin duplicar altas o versiones.

Revisión visual independiente: ningún P0/P1; identificó P2 de códigos largos de biblioteca invadiendo el editor a 1440px, aunque el documento no desbordaba. Corregido con pistas/tarjetas encogibles y ajuste de palabras en `Categories.razor.css`. Recaptura en seis tamaños, Axe/overflow/errores cero y comprobación geométrica de todas las tarjetas contenidas en la lista. Revisor delta: **ship, P2 resuelto**. Detector Impeccable de seis fuentes Razor/CSS: `[]`; documentador actualizó solo prosa de DESIGN, tokens intactos.

Publish Release local correcto, `blazor.web.js`/`blazor.server.js` incluidos, EF sin cambios de modelo pendientes. Las comprobaciones UI anteriores locales **78** y suite local **97/0/10** se conservan como historia separada, no se suman a esta pasada.

## Conservación final y fotografías

Comparación multiconjunto de las **42 tablas postmigración**: **ninguna fila anterior perdida o modificada**. Solo adiciones de fixtures: **195 filas en 30 tablas**, identificadas en `fixture-rows.private.json`; Identity, security y los historiales de migración sin delta. Activos **61→64**, fotografías **27→30**, categorías **9→11**. Los 61 activos anteriores incluyen pruebas históricas, no se declaran bienes empresariales confirmados.

Las tres fotos nuevas se consultaron en Cloudinary como **image/authenticated**, con versión y AssetFolder correctos; se descargaron privadamente y se verificaron bytes/SHA-256 y formato. Tres fotos históricas también conservaron hash. Los dos borradores anteriores mantienen código/categoría/estado.

Data Protection: dos claves históricas descifradas con C+A/B; protect/unprotect y recuperación del payload en otro proceso con **generación automática deshabilitada**, cero llaves nuevas. El host UI usa DP efímero solo para cookies de transporte; no reemplaza ni escribe el llavero real. La cookie procede de la cuenta Identity activa existente; no certifica un inicio de sesión por contraseña ni crea cuentas.

## Fixtures conservados

Prefijo UI **`VALIDA_FICHA_14B2A240`**. Categorías A=`f2319974-1bd4-4d98-848f-f6c59e86503b` y B=`95dfaeea-2e90-405e-8dfe-b4a0886f4968`. Biblioteca Tono identidad `019b9126-5cbc-48f1-a4e7-6ccfcec4af36` (v1/v2), Baterías identidad `7e030223-1755-42c2-be47-bf3b7b05c127` (v1).

| Código de activo | ID | Estado final |
|---|---|---|
| `VALIDA_FICHA_14B2A240_01` | `32ecb46b-c08f-4a0b-bfa8-d11294b03f7b` | Definitivo, categoría B, Libre, dos custodias cerradas |
| `PRUEBA_6e938ab5bd0e` | `eeca47a7-8040-43fb-9da1-c906411ca805` | Regresión persistente, definitivo con foto |
| `REG_SIMPLE_META_84584759566d` | `84584759-566d-4f0f-84e9-d3aa6c138f80` | Regresión de metadata, definitivo con foto |

| Foto ID | Activo | Versión | Formato/bytes |
|---|---|---:|---|
| `6d95f389-c758-4729-9b8a-dff2f8506b56` | fixture UI | 1796067776 | JPG 640×480 / 15807 |
| `4fafdab6-b73f-4b7f-bbb4-58a4b5bd6b76` | REG_SIMPLE_META | 1796068866 | PNG 400×240 / 950 |
| `b2625991-c15d-41c6-94a2-963b02b7258d` | PRUEBA | 1796068867 | PNG 400×240 / 950 |

Public IDs exactos, todos en AssetFolder `inventariocpr-pruebas/fichas-configurables-20261130`:

- UI: `inventario/equipos/32ecb46bc08f4a0bbfa8d11294b03f7b/46ca02c770d2484aaea5c64ffd16134e`; SHA-256 `ED144996E738D98A1639919F78CF2850B01D0FDF618FCA059AAA1F949AB00D3B`.
- REG: `inventario/equipos/84584759566d4f0f84e9d3aa6c138f80/5b9c1cd7a3b140d9bb9ce16462b6e5c4`.
- PRUEBA: `inventario/equipos/eeca47a7804043fb9da1c906411ca805/b708153134c3419986f44048e77734b6`.
- Los dos PNG comparten SHA-256 `843803EFABC4A7412F4F8A64D0B33202E40932AC575797C7C840458247582788`. Compartir hash no autoriza ampliar una limpieza. El JPG es la imagen ilustrativa `sillas.jpg` cuya fuente consta en el harness anterior; no evidencia física de un activo.

Contexto auxiliar UI: propietaria `7e1c5b7e-2921-4f54-821c-bfd73c543902`, usuaria `287a11d4-3db5-4a1e-adbe-6005acbd78f2`, departamento `ad329e8b-4890-4adf-aba0-6293173191e8`, área `a88a3855-3828-4b7d-92e8-6d803e85c91b`, sede `01566e44-794e-4b17-84c7-26249e9e16d4`, oficina `7a2d67bf-c59e-41a2-96a5-f765387d0c70`, custodios A=`6df1bfb2-203f-40e6-9e65-adb12071d792` y B=`86c6f1d1-034b-4214-8d65-77860bb6d771`. El manifiesto externo completo identifica además definiciones, snapshots y filas; el delta privado enumera todas las adiciones, incluidas auxiliares de la suite. **No eliminar por prefijo ni usar estos IDs como autorización de limpieza.**

## Evidencia y cierre

- Directorio privado externo: `C:\Users\jose1\AppData\Local\Temp\opencode\forms-neon-validation-20261130`.
- Informes: `preflight.result.json`, `backup.result.json`, `recovery.result.json`, `migration.result.json`, `postflight.result.json`, `preservation.result.json`, `final-report.result.json`, `dp-protect.result.json`, `dp-verify.result.json`, `browser-final.result.json`; suite `forms-neon-release.trx`; manifiesto `fixture-manifest.json`.
- Respaldos, cookies y payload DP son privados y no se versionan. Capturas/reportes de UI ignorados en `.impeccable/review/forms-neon-*`, agregado `forms-neon-final-results.json`.
- Host HTTPS7467 y PostgreSQL local55441 detenidos al terminar. No se eliminaron fixtures ni fotos remotos.
- `git diff --check` aprobado (solo avisos LF/CRLF); sin diferencias en la migración DynamicAssetCategories/designer/SQL ni en el código Data Protection.
- Sin certificación de cámara física, Safari, Docker/Linux o sesión autenticada del nuevo código en Render. La versión publicada sigue siendo **fb40096**; publicar esta corrección requiere autorización nueva.
