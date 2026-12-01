# Esquema de categorías y valores generales

**Extensión posterior 2026-11-30:** mantener esta migración aplicada intacta. El esquema adicional de biblioteca, definición completa de ficha y filas repetibles está en `CONFIGURABLE_FORMS_SCHEMA.md` (20261130165025_ConfigurableCategoryForms), ya aplicado con autorización solo a test-migracion-inicial; no repetir. Evidencia en `CONFIGURABLE_FORMS_NEON_VALIDATION.md`. Ya no se usa perfil/nombre para imponer campos; las descripciones Computer/General siguientes corresponden a la versión anterior.
**Aplicado con autorización solo a Neon test-migracion-inicial, 2026-11-27.** Migración `20261127183955_DynamicAssetCategories`, branch br-flat-smoke-b4kdmosq/endpoint ep-raspy-dream-b476uukh. Preflight, recuperación local de36tablas/574filas, aplicación y preservación aprobados; evidencia en `DYNAMIC_CATEGORIES_NEON_VALIDATION.md`. No autoriza otra rama ni publicación.

## Arquitectura

Se amplía el modelo relacional: no una tabla por categoría ni JSONB universal. `CategoryAttributeDefinition` versionada se reutiliza; valores generales se separan de la ficha informática. Identidad lógica `(CategoryId,Key)` y revisión con Id propio. Opciones: clave estable lógica y FK al ID de la revisión exacta.

| Tabla existente | Ampliación |
|---|---|
| `equipment_categories` | Code, Description, Icon, IsActive, Revision; conserva Id, Name, TechnicalProfile |
| `category_attribute_definitions` | Help, IsRequired, IsActive, SortOrder, Minimum, Maximum, MaxLength; ocho tipos |

`TechnicalValueKind`: Text, LongText, Integer, Number, Date, Boolean, Select, MultiSelect. Los tres anteriores conservan nombre/significado; EF convierte a string. Definiciones antiguas quedan activas/opcionales, sin convertir sus valores. `equipment`, `technical_configurations`, `technical_attribute_values`, RAM/discos y fotos/custodia/Identity/DP conservan su estructura histórica.

## Cuatro tablas nuevas

| Tabla | Propósito |
|---|---|
| `category_attribute_options` | Clave/etiqueta/actividad/orden por DefinitionId; clave única; identidad alternativa Id+DefinitionId |
| `asset_characteristic_revisions` | Snapshot de EquipmentId/CategoryId, Revision, actor, UTC y motivo; único EquipmentId+Revision; identidad alternativa Id+CategoryId |
| `asset_characteristic_values` | Un valor por snapshot/definición, columnas TextValue, IntegerValue, DecimalValue, DateValue, BooleanValue o IsSelection; FKs compuestas a revisión/definición de la misma categoría |
| `asset_characteristic_selections` | PK ValueId+OptionId y FKs compuestas a valor/opción de la misma definición |

Todas las FKs son RESTRICT. Vacío escalar no genera fila. Una lista necesita selecciones; Select exactamente una, comprobado por constraints triggers diferidos al final de transacción.

## Tipos, integridad y auditoría

- Texto hasta 8000, Text hasta 500, con máximo individual opcional. Entero bigint limitado en aplicación a 14 dígitos; decimal numeric(18,4), sin redondeo silencioso. Fecha date/DateOnly; false booleano no es ausencia.
- CHECK exige exactamente un escalar o selección. Trigger verifica tipo y límites de la revisión de definición. Conservar definición anterior mantiene válido un hecho ante límites nuevos.
- Triggers impiden modificar/borrar definiciones, opciones, snapshots, valores y selecciones, y añadir contenido a snapshots/definiciones ya confirmados. Admiten padre/hijos dentro de la transacción y sus subtransacciones de SaveChanges.
- Categorías no se borran; código estable y perfil estable si está usado. Servicio bloquea tipo/unidad incompatibles y conserva claves/opciones históricas.
- Actor Identity obtenido en servidor, revisiones esperadas, locks y recibo RequestId/huella en `equipment_operations` para cambios administrativos/reclasificación.
- `equipment.DraftPayload` conserva strings de entrada incompleta como buffer de edición, no como almacenamiento definitivo. El servicio convierte/valida a tipos antes de confirmar.

## Índices/consultas

Código de categoría único para códigos no vacíos; definiciones CategoryId+Key+Revision; opciones DefinitionId+Key; snapshots EquipmentId+Revision; valores RevisionId+DefinitionId; índices DefinitionId+DecimalValue/IntegerValue/DateValue para filtros futuros. FKs de selección indexadas. Se consulta la revisión máxima por clave y el snapshot máximo por activo.

Inventario ya filtra CategoryId/empresas y conserva conteos de definitivos. Filtros arbitrarios de características/analítica avanzada **son futuros**, no una UI anunciada como implementada.

## Backfill y migración

- Categorías anteriores reciben `CAT-` + GUID sin guiones en mayúsculas; **solo código administrativo de categoría, jamás código patrimonial**.
- No cambia IDs/nombres/perfiles, valores técnicos ocultos, RAM/discos, empresas/custodias/fotos. No crea bienes de ejemplo, revisiones ficticias, usuarios o empresas.
- Down tiene guarda contra configuración/historia nuevas; no es un plan de rollback de producción ni permiso para borrar datos.

SQL: `Infrastructure/Persistence/Migrations/DynamicAssetCategories.review.sql`, generado sin credenciales con factoría ficticia:

```powershell
dotnet ef migrations script 20261116181150_CompaniesAndEquipmentCustodies 20261127183955_DynamicAssetCategories --idempotent --project .\InventarioCPR\InventarioCPR.csproj --context InventoryDbContext --configuration Release --output .\InventarioCPR\Infrastructure\Persistence\Migrations\DynamicAssetCategories.review.sql -- --registration-design-only
dotnet ef migrations has-pending-model-changes --project .\InventarioCPR\InventarioCPR.csproj --context InventoryDbContext --configuration Release -- --registration-design-only
```

No repetir database update en la rama ya migrada ni ejecutar contra otra sin autorización. Las pruebas ordinarias con `INVENTARIOCPR_CATEGORIES_LOCAL_POSTGRES` siguen limitadas a loopback postgres y bases aleatorias `inventariocpr_categories_test_<GUID>`. Los opt-ins Neon se habilitaron solo en la validación real autorizada y no pasan a ser el comportamiento predeterminado. Detalle funcional en `DYNAMIC_CATEGORIES.md`; resultados reales en `DYNAMIC_CATEGORIES_NEON_VALIDATION.md`.
