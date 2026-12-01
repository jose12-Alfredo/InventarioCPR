# Fichas completamente configurables — corrección del catálogo

**ValidaciónUXposterior01/12:** generación automática deidentificadores/códigos yediciónsimplificada ya comprobadas con Neon/Cloudinary reales,114/0/0y84checksUI. MigraciónSimplifiedInventoryExperienceaplicada únicamente a ramaautorizada;commit/pushcondicionalautorizado,sin cambiosconfiguración/DP. Ver `SIMPLIFIED_UX_NEON_VALIDATION.md`. Las notas locales siguientes son históricas.

**Extensión local01/12/2026:** la arquitectura descrita se conserva, pero el flujo administrativo ahora genera códigos/claves automáticamente, usa nombres visibles, edición contextual y búsqueda de biblioteca; los activos nuevos ofrecen código automático/manual. Uso actual, comparación de esfuerzo, capturas y migración adicional preparada en `SIMPLIFIED_UX.md`. No se aplicó esta extensión a Neon ni se publicó. Los detalles de interfaz siguientes describen la fase anterior y deben leerse junto a esa actualización.

**Implementación y validación real autorizada, 30 de noviembre de 2026.** Esta fase corrige la limitación de la versión anterior: **una categoría nueva nace vacía y su nombre o perfil histórico no añade ningún campo**. Todo elemento específico lo configura Administrador/Sistemas. Migración aplicada solo a test-migracion-inicial; suite **107/0/0**, UI **132checks/42funcionales** con Neon/Cloudinary reales. Evidencia exacta en `CONFIGURABLE_FORMS_NEON_VALIDATION.md`. No hubo commit, push, despliegue ni cambios de production/Data Protection.

**Cierre aprobado por el usuario:** preparación final de publicación en `../RELEASE_READINESS.md` y `../DEPLOYMENT.md`, con última auditoría de tres contextos sin pendientes, Build/PublishRelease y revisión de secretos correctos. fb40096 no interpreta bloques/grupos y no sirve como rollback operativo con escrituras. Inventario completo de pruebas en `TEST_DATA_INVENTORY_20261130.md`; limpieza solo preparada, publicación todavía requiere autorización.

## Un único administrador

En **Categorías y fichas**:

1. **Nueva categoría vacía**: código administrativo, nombre, descripción, icono y actividad. No existe un selector Computer/General que imponga controles.
2. **Características**: crear un elemento o revisar/agregar uno de **Biblioteca reutilizable**. Ordenar con Subir/Bajar; editar nombre, ayuda, actividad, obligatoriedad y validaciones correspondientes.
3. **Vista previa**: utiliza `ConfiguredAssetFields`, el mismo componente de registro rápido/completo/edición, incluidos módulos, discos y filas de grupos. La vista previa no guarda activos.
4. **Duplicar esta configuración**: indicar código/nombre nuevos; copia características, bloques, grupos, orden, requisitos, límites, opciones, actividad y referencias de biblioteca. No copia activos, valores, fotos, custodias ni historial de activos.

El ejemplo validado crea **Laptop** sin campos, agrega **Marca, Modelo y Pantalla** y registra un activo mostrando solo esos tres. Después agrega RAM y almacenamiento desde biblioteca, sin cambiar código ni ejecutar otra migración, carga dos módulos y dos discos y desactiva RAM. La RAM desaparece de las capturas, pero permanece en sus datos/revisiones.

## Elementos disponibles

| Elemento | Configuración / almacenamiento |
|---|---|
| Ocho tipos simples | Texto corto/largo, entero, decimal, fecha, Sí/No, selección única/múltiple; valores relacionales tipados existentes |
| Marca, Modelo y Número de serie | Adaptadores a las relaciones/columnas actuales; no se duplican como texto de atributos |
| Procesador | Fabricante/modelo/denominación actuales, con detalles avanzados |
| RAM y módulos | Total, lista de módulos, cálculo si se declaran completos; conserva slots, tecnología y series históricas |
| Almacenamiento | Varias unidades, capacidad/unidad/tecnología/interfaz; conserva posiciones/series anteriores |
| Sistema operativo | Campo especializado existente |
| Grupo normal | Un conjunto de campos simples y hasta una ocurrencia |
| Grupo repetible | El mismo conjunto con varias filas, identidad interna estable, orden y límites de filas |

Los tipos de adaptador son una lista controlada de código, como cualquier tipo de dato. Los tipos de bienes no son una lista programada. No se admiten scripts, fórmulas, SQL, nombres de componentes arbitrarios ni grupos anidados. Grupos de un nivel: hasta 25 campos simples y hasta 100 filas; la categoría admite hasta 100 elementos raíz. Se conserva el límite de tamaño del borrador: 65.536 caracteres de JSON, sin truncamiento silencioso.

Se puede guardar cualquier característica o grupo en la biblioteca para usarlo en más categorías. La biblioteca inicia con los siete adaptadores existentes y recoge versiones reutilizables de las características simples anteriores. Crear una categoría nueva no los vincula automáticamente.

### Versiones y cambios

- Biblioteca y configuración de categoría son distintas. Guardar una versión nueva **no actualiza categorías**; cada ficha revisa y aplica explícitamente la versión elegida.
- Claves, clases de elemento, tipos y unidades existentes no se reutilizan con otro significado; una incompatibilidad requiere otra identidad. Opciones retiradas se conservan históricamente, como en el sistema anterior.
- La ficha puede ajustar orden, ayuda, obligatoriedad, actividad y límites por categoría. Nuevos requisitos no invalidan ni bloquean retroactivamente definitivos anteriores.
- Un adaptador de almacenamiento único no puede aparecer dos veces activo en la misma ficha. Modelo utiliza la estructura comercial ligada a Marca: la administración exige configurar Marca antes de Modelo y no la añade silenciosamente. Para desactivar Marca se debe retirar primero Modelo; no se inventa una marca para guardar un modelo.
- Campos simples dentro de un grupo pueden tener su propia serie, etiqueta u otros conceptos de la fila: su ámbito es el grupo, no el campo principal del activo.

## Guardado parcial sin pérdida

La captura declara qué adaptadores modificó. El servidor vuelve a resolver la ficha vigente y valida permisos, revisiones, tipos y requisitos; ignora la decisión del cliente sobre perfiles.

- Editar Procesador conserva RAM/discos/SO no modificados, aunque estén ocultos o desactivados. Las revisiones técnicas nuevas clonan metadata anterior de bloques no tocados, incluidos números de serie/posiciones.
- Desactivar un campo/bloque no borra sus valores, no crea una revisión técnica vacía y no altera revisiones anteriores. Marca/modelo/serie ocultos también se restauran desde persistencia, en vez de interpretar ausencia de controles como borrado.
- Datos especializados conservados se consultan en el expediente, incluido un historial de procesador, módulos, discos, SO y atributos técnicos anteriores. Esto no habilita su edición cuando no están configurados.
- Guardar/finalizar un borrador reabierto materializa todos sus adaptadores **activos guardados**, aunque no se hayan vuelto a tocar en la sesión; los tests comprueban que no se pierdan marca/RAM al cambiar únicamente el nombre.
- Retirar una fila de grupo significa que no pertenece al nuevo snapshot; sus filas/valores anteriores siguen en el historial. Ordenar no identifica filas por su índice: cada ocurrencia conserva un GUID estable, distinto del ID de fila de cada revisión.

El almacenamiento actual de CPU/RAM/discos no se sustituye por JSON ni por strings. JSONB se utiliza para la **especificación administrativa versionada** de biblioteca, no para los hechos definitivos. Los valores simples/repetidos siguen en columnas tipadas y FKs de opciones.

## Reglas generales conservadas

Código único, nombre, categoría, empresas/área, sede/ubicación, condiciones, observaciones, fotografías y custodia siguen compartidos. No se generan ni cambian códigos patrimoniales al configurar, duplicar o reclasificar una ficha. Las altas nuevas requieren la fotografía principal real confirmada.

Propietaria/usuaria/área y custodia continúan en Asignaciones, independientes de la categoría. Solo Libre/Ocupado, derivados de custodia. El expediente sigue en ventana amplia, sin lateral permanente.

Reclasificación ya no se decide por Computer/General: archiva valores del origen, conserva almacenamiento especializado, fotos, empresas y custodias y valida la ficha destino. Los valores simples/grupos del destino se completan en su flujo separado. Los adaptadores obligatorios del destino deben tener datos conservados antes de confirmar; si faltan, el servicio exige completarlos o revisar el requisito, sin rellenarlos automáticamente.

## Migración: no consolidar una ya aplicada

La lectura autorizada de **solo lectura** confirmó en `test-migracion-inicial`, rama `br-flat-smoke-b4kdmosq`, endpoint `ep-raspy-dream-b476uukh`, que **`20261127183955_DynamicAssetCategories` ya está aplicada**. El informe que la describía sin aplicar correspondía a una etapa anterior. No se modificó esa migración, su designer o SQL aplicado.

Se conserva y se añade **`20261130165025_ConfigurableCategoryForms`**, con SQL `Infrastructure/Persistence/Migrations/ConfigurableCategoryForms.review.sql`. **Ya aplicada con autorización exclusivamente a la rama indicada**, tras respaldo/recuperación; no repetir. Su backfill crea una **configuración explícita inicial equivalente a la ficha anterior** para las categorías existentes y adapta a biblioteca sus campos; no cambia activos ni revisiones técnicas. El uso de metadatos antiguos en ese backfill es único y no queda como regla de runtime para categorías nuevas. Detalles en `CONFIGURABLE_FORMS_SCHEMA.md` e informe real.

## Pruebas locales y capturas — etapa previa

PostgreSQL local desechable y ASP.NET Identity ficticio real. Las pruebas cubren Laptop vacía, tres campos, bloques añadidos posteriormente, múltiples módulos/discos, guardado parcial con bloques desactivados, metadata técnica anterior, biblioteca con aplicación independiente, duplicación sin bienes, grupos normales/repetidos, filas históricas, límites, permisos, rechazo de código arbitrario, borradores reabiertos y reclasificación por configuración. El SQL revisado se compara con EF y se ejecuta dos veces en una base aleatoria local.

Suite Release de esa etapa: **97 aprobadas,0 fallidas,10 omitidas de107**, incluidos ocho tests nuevos de ficha unificada y las regresiones locales de fotos/asignaciones/DP. La pasada real posterior habilitó los opt-ins autorizados y terminó **107/0/0**. Build/publish Release correctos, boot Blazor incluido y EF sin cambios de modelo pendientes.

Navegador local de esa etapa: **78 checks = 60 de diez estados +18 de grupos/reclasificación**, en 360×800,390×844,768×1024,1024×768,1440×900,1920×1080; **Axe0, overflow0, errores0**. Creación de fichas/biblioteca/grupos y captura/persistencia de filas hechas desde UI. El grupo normal se limita a una ocurrencia; el cambio de categoría con grupos conserva código/foto,15.6 de pantalla anterior y16GB RAM. Sistemas puede administrar, Consulta no; tacto Chromium sintetizado aprobado. Foto PNG procesada en memoria. Se conserva separada de la pasada real posterior de132checks, que sí usó Cloudinary/Neon y los diez tests remotos autorizados.

Capturas ignoradas en `.impeccable/review/forms-*`, resúmenes `forms-browser-results.json` y `forms-supplement-results.json`. Ejemplos:

- `forms-three-field-preview-1440x900.png`
- `forms-quick-three-fields-360x800.png`
- `forms-configured-ram-disks-1024x768.png`
- `forms-library-768x1024.png`
- `forms-group-editor-1920x1080.png`
- `forms-repeating-group-capture-390x844.png`
- `forms-duplicated-category-390x844.png`
- `forms-normal-group-preview-768x1024.png`
- `forms-reclassification-with-groups-390x844.png`
- `forms-group-history-1440x900.png`

Son capturas de trabajo, algunas desplazadas a la sección activa. No certifican cámara física/Safari/Render. Impeccable detectó `[]`; revisión independiente pidió estado visible de subsección y lista de biblioteca compacta, se corrigieron y se recapturó la matriz; verdict **ship**, ambos fixes resueltos. El suplemento solicitó mostrar las entradas históricas, no solo el encabezado: se reemplazaron seis capturas con historia expandida y aprobó el nuevo suplemento. DESIGN.md mantiene tokens y documenta la extensión.

Informes externos: `C:\Users\jose1\AppData\Local\Temp\opencode\configurable-forms\configurable-forms-final.trx`, `browser\result.json` y `browser\supplement.result.json`. Al cerrar se detuvieron HTTPS7465 y PostgreSQL55441; el cluster local no conserva bases inventariocpr_* de estas pruebas. No se limpió ningún dato remoto. `git diff --check` pasó (avisos informativos LF/CRLF); la migración anterior aplicada, su designer/SQL y el código Data Protection no tienen diferencias.
