# Esquema de fichas configurables y biblioteca

**Autorización posteriorUX01/12:** SimplifiedInventoryExperience ya aplicada exclusivamente a test-migracion-inicial/br-flat-smoke-b4kdmosq;44tablas/3triggersde códigos/cero pendientes. No repetir ni modificar migraciones aplicadas. Backup/recuperación y conservación en `SIMPLIFIED_UX_NEON_VALIDATION.md`; la descripción «preparada/no aplicada» del siguiente párrafo corresponde a la etapa local previa.

**Extensión local posterior01/12/2026:** se conserva intacta esta migración ya aplicada. `SIMPLIFIED_UX.md` documenta la nueva columna de prefijo y dos tablas de contador/reservas en20261201144321_SimplifiedInventoryExperience, **preparada y probada localmente, no aplicada a Neon**. Las identidades/tipos/opciones/FKs de fichas anteriores se conservan; la generación de claves nuevas ocurre en servidor, no por reescribir historia.

**30/11/2026 — migración aditiva aplicada con autorización solo a test-migracion-inicial.** Se conserva intacta `20261127183955_DynamicAssetCategories`. **`20261130165025_ConfigurableCategoryForms` ya aplicada**: 42tablas,4triggers nuevos,cero pendientes. Respaldo/recuperación y conservación en `CONFIGURABLE_FORMS_NEON_VALIDATION.md`. No repetir ni ejecutar en otro destino sin autorización.

## Extensión del modelo anterior

- `CategoryAttributeDefinition` mantiene claves/revisiones/valores previos y añade `ControlKind`, `GroupKey`, repetibilidad/límites de filas y referencia lógica de biblioteca+versión.
- `ControlKind` es Simple, Group o uno de siete adaptadores controlados: Brand, Model, Serial, Processor, Ram, Storage, OperatingSystem. Computer/General no intervienen en el renderizado ni autorizan escrituras de bloques.
- `CharacteristicLibraryRevision`: IdentityId/Revision, código estable, nombre, SpecificationJson JSONB, actividad, actor y UTC. Filas inmutables; unicidad de identidad/versión y código/versión. La identidad estable no se reutiliza para otro tipo/unidad. Referencia de biblioteca de la categoría validada en servidor; una actualización crea revisión explícita de las definiciones de destino, no cambia otras fichas.
- `AssetCharacteristicGroupRow`: ID de fila por snapshot, RevisionId/CategoryId, clave de grupo, OccurrenceId estable y orden. FK compuesta a snapshot; índice único snapshot/grupo/ocurrencia.
- `AssetCharacteristicValue` añade GroupRowId opcional. FKs compuestas mantienen misma revisión/categoría; valores raíz únicos por revisión/definición y valores agrupados únicos por fila/definición. No se copian valores existentes a otro formato.

Los hijos de grupo son definiciones Simple con clave estable `grupo__campo` y `GroupKey`; las claves de grupo/hijo se limitan a30caracteres, dentro del límite original de80. No hay anidación. Cada campo utiliza las ocho columnas/tipos/opciones ya desarrollados. Una fila agrupada no equivale a un activo ni a una cantidad de almacén.

## Adaptadores a estructuras existentes

Marca/modelo/serie usan las relaciones y columnas de Equipment/Brand/CommercialModel. Procesador, RAM/módulos, almacenamiento/discos y SO usan TechnicalConfiguration/RamModule/StorageUnit, sin duplicación ni strings que reemplacen los componentes. Una revisión técnica puede conservar la categoría de sus definiciones antiguas tras reclasificar el activo, manteniendo las FKs de TechnicalAttributeValue originales.

Las escrituras declaradas del formulario son una intención, no autorización: el servidor las cruza con la ficha actual y la revisión esperada. Bloques no tocados se hidratan de persistencia y no se vacían. Los clientes anteriores solo pueden modificar adaptadores presentes en las definiciones; no se mantiene un fallback que reactive perfiles. La finalización materializa el borrador completo guardado y no pierde valores al reabrirlo.

## Bootstrap de compatibilidad, ejecutado una sola vez

La migración prepara siete entradas iniciales de biblioteca y definiciones explícitas equivalentes a los controles de la versión anterior en categorías existentes. También publica versiones reutilizables de las características simples anteriores. Las categorías existentes conservan IDs/códigos, valores y referencias; se incrementa la revisión de ficha para que se revise la configuración en sesiones antiguas.

No se crean activos, cantidades, fotos, custodias, usuarios, empresas o historia técnica ficticia. No se copia RAM/discos a las tablas genéricas. La condición de perfil/datos antiguos solo se usa en SQL de backfill; no permanece en creación/renderizado de categorías nuevas.

Si una clave anterior colisiona con un identificador de bloque de compatibilidad, el SQL se detiene para revisar el mapeo antes de migrar. No sobrescribe esa definición ni omite silenciosamente un control anterior.

## Integridad y rollback

Se conservan los triggers/checks/FKs de la migración anterior. Nuevos triggers protegen biblioteca/filas de grupo contra UPDATE/DELETE y contra añadir a un snapshot confirmado; verifican que el valor agrupado referencia la fila y grupo correctos y que los adaptadores no se almacenen como escalares. El servicio valida tipos, límites, cardinalidades, revisión, claves y pertenencia.

Filas retiradas siguen en snapshots anteriores. Nuevas restricciones no reescriben hechos previos; revisiones y opciones anteriores permanecen referenciadas. Down rechaza eliminar configuraciones/grupos/historia utilizados: no se presenta como reversión de producción. Mantener esquema y recuperar/corregir de manera controlada ante una futura publicación fallida.

## Revisión y prueba

`ConfigurableCategoryForms.review.sql` se genera con factoría de diseño ficticia, sin credenciales; el test compara su contenido con EF y ejecuta el propio archivo dos veces en PostgreSQL loopback. La migración anterior aplicada no se reescribe ni se consolida.

```powershell
dotnet ef migrations script 20261127183955_DynamicAssetCategories 20261130165025_ConfigurableCategoryForms --idempotent --project .\InventarioCPR\InventarioCPR.csproj --context InventoryDbContext --configuration Release --output .\InventarioCPR\Infrastructure\Persistence\Migrations\ConfigurableCategoryForms.review.sql -- --registration-design-only
dotnet ef migrations has-pending-model-changes --project .\InventarioCPR\InventarioCPR.csproj --context InventoryDbContext --configuration Release -- --registration-design-only
```

No repetir database update ni realizar limpieza en Neon. Los tests locales usan `INVENTARIOCPR_CATEGORIES_LOCAL_POSTGRES`, solo base administrativa postgres en loopback y bases aleatorias. La UI inicial usó localhost7465 con Identity/PG locales y fotos en memoria; la validación posterior autorizada usó HTTPS7467 con Neon/Cloudinary reales, suite107/0/0 y132checksUI. No cambia producción ni DP de la aplicación.
