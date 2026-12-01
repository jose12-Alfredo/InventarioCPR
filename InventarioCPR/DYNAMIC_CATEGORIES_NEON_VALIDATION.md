# Categorías dinámicas — validación real autorizada

**Alcance histórico:** estos resultados pertenecen a la primera versión publicada en fb40096, anterior a la corrección de fichas completamente configurables del30/11. No acreditan una migración o validación remota de esa corrección. Estado actual local y nueva migración en `CONFIGURABLE_FORMS.md`/`CONFIGURABLE_FORMS_SCHEMA.md`; no extender autorizaciones de este documento al trabajo nuevo.
**27 de noviembre de 2026. Resultado: validación real aprobada; código sin commit/push/despliegue.** Se aplicó exclusivamente `20261127183955_DynamicAssetCategories` a la rama autorizada y se operó mediante un host HTTPS local con Neon/Cloudinary reales. No se conectó a production ni se modificaron credenciales, roles o certificados.

**Autorización posterior:** el usuario pidió «subilo» después de esta entrega. Se autoriza publicar el módulo/documentación revisados y comprobar Render. Este documento conserva los resultados del cierre de validación anterior a esa subida; no autoriza repetir migraciones, cambiar destinos/secretos ni limpiar datos.

## Destino, SQL y recuperación antes de aplicar

- Rama PostgreSQL comprobada: **`br-flat-smoke-b4kdmosq`**, `test-migracion-inicial`.
- Endpoint comprobado: **`ep-raspy-dream-b476uukh`**; host pooled `ep-raspy-dream-b476uukh-pooler.c-6.us-east-2.aws.neon.tech`, base `neondb`, TLS **VerifyFull**.
- Servidor observado: PostgreSQL 18.7. Las conexiones de desarrollo/migración coinciden y difieren de NeonDirect; no se abrió una conexión a NeonDirect.
- Aplicadas previamente: InitialInventorySchema, EquipmentPhotoHistory, EquipmentDraftFinalization y CompaniesAndEquipmentCustodies. Única pendiente: **DynamicAssetCategories**. Identity/DP sin pendientes; modelo igual a la migración preparada.
- SQL revisado igual al generado por EF; SHA-256 del archivo original ejecutado: `03B2BD644A877E54CEF089B18ED4C2A300BCA6BB8C7481A3AEC9CE1FB870F34C`. La copia versionada normaliza el fin de archivo, sin alterar ninguna sentencia. Aditivo; no elimina tablas/filas ni modifica códigos de activos, fotos, Identity o DP. El UPDATE de backfill solo asigna código administrativo a categorías antiguas.
- Baseline: **36 tablas, 574 filas, 55 activos, 21 fotos, 6 periodos de custodia, 30 operaciones, una cuenta Identity y dos claves DP**.

Se creó una copia lógica consistente RepeatableRead de las tablas public/security, columnas almacenadas/generadas, FKs/restricciones/nulabilidad, índices, triggers, tres secuencias y scripts EF del esquema previo. Archivo privado con ACL restringida; huella **`EBC8FD571D36F7DE88C335D222C949E24DE53DBDA85DD0BFDAE7E3A722A65B1F`**.

Se restauró en base aleatoria exclusivamente en `127.0.0.1:55441`, comparando **36 tablas/574 filas**, columnas, nulabilidad, restricciones, índices, triggers y secuencias. Los triggers de usuario se deshabilitaron temporalmente **solo en esa copia local** para importar periodos de custodia originales y después se rehabilitaron/verificaron. La base de ensayo se eliminó.

El ensayo resolvió dos diferencias del entorno mínimo local: zona UTC mediante offset fijo y representación de NOT NULL en pg_constraint de PG18 frente a PG17. Se comparó la nulabilidad real, no se omitió esa garantía; los datos siempre coincidieron. La aplicación remota no se inició hasta obtener el resultado de recuperación aprobado.

Esto verifica recuperación lógica del esquema/datos administrados por la aplicación, no PITR, roles/grants de servidor o una restauración física de Neon. El respaldo contiene hashes Identity y claves cifradas y permanece fuera de Git; certificados en su custodia existente.

## Aplicación y conservación

La aplicación del único SQL aprobado utilizó transacción explícita, locks contra escritores, timeout de locks de 5 segundos y sentencias de 90 segundos. Antes se verificaron huellas de respaldo/SQL y ausencia de cambios desde la copia. Antes del COMMIT se compararon todas las filas/columnas almacenadas anteriores y se comprobaron backfill y tablas nuevas vacías.

Postflight independiente: **cero pendientes, 40 tablas y 12 triggers nuevos habilitados**. No hubo seeds de categorías/activos. Las categorías antiguas conservaron IDs/nombres/perfiles y recibieron Code `CAT-<GUID>`; los códigos patrimoniales no cambiaron.

La auditoría posterior a todas las pruebas comparó multiconjuntos de huellas de filas de las **40 tablas del baseline postmigración**: ninguna fila anterior modificada/perdida. Identity, claves y los tres historiales sin cambios. Los 55 activos y 21 fotos anteriores conservan sus referencias, datos técnicos, empresas, custodias y movimientos.

## Pruebas desde interfaz: categorías arbitrarias

Prefijo del escenario: **`VALIDA_CAT_32DA957C`**. Estas cuatro categorías se crearon y configuraron mediante `/categorias`, no mediante seeds, cambios de código o migraciones por tipo de bien:

| Categoría ficticia | ID conservado | Código |
|---|---|---|
| Sillas, luego renombrada «Sillas ficticias revisadas» | `259024b0-a2db-4c05-a3c2-f9bd72679ad7` | `VALIDA_CAT_32DA957C_SILLAS` |
| Escritorios | `60be69f9-7fc3-45bb-9f5c-84f8d260c7af` | `VALIDA_CAT_32DA957C_ESCRITORIOS` |
| Heladeras | `512850b2-6b16-48cb-933e-c4082b7ba0f7` | `VALIDA_CAT_32DA957C_HELADERAS` |
| Aires acondicionados | `f1cd3516-b1d1-45b0-87f0-156431c3aa82` | `VALIDA_CAT_32DA957C_AIRES` |

Cada categoría recibió los ocho tipos: Color/Text, Detalle/LongText, Componentes/Integer, Medida/Number, Fecha/Date, Comprobación/Boolean, Material o tipo/Select y Accesorios/MultiSelect. Se configuraron unidades (cm, litros o BTU/h), límites numéricos, longitud de texto, selección obligatoria, opciones y orden. Se editó ayuda y se reordenó desde UI. La vista previa mostró el mismo formulario generado del registro.

Se registraron cuatro activos generales, incluyendo el paso Registro rápido → completar ficha, sin CPU/RAM/discos. Se guardaron borradores, se comprobó bloqueo sin foto, se subió un JPG real a Cloudinary y se finalizó. Se reabrieron los expedientes con los ocho valores tipados; todos conservan foto obligatoria. No se guardaron categorías empresariales definitivas ni CPRSA/DMA/MAA.

### Evolución e incompatibilidades

- En Sillas se añadieron Tapizado opcional y Respaldo regulable obligatorio. Se editó el definitivo anterior dejando ese obligatorio nuevo sin responder: guardó y siguió definitivo.
- Se desactivaron Color y la opción seleccionada original de Material o tipo; se conservaron sus valores y etiquetas históricas, incluso al editar después el activo.
- Se renombró Sillas, conservando ID/código de categoría.
- Clasificación propietaria/usuaria/área aplicada a los cuatro generales; sede/ubicación e inspecciones mantienen su flujo. Asignación a trabajador A, reclasificación compatible Sillas→Escritorios, transferencia compartida a B y devolución, todo desde la interfaz.
- Comparación inmediatamente antes/después de reclasificar: **mismo código/ID, PhotoEvidence/principal, ID exacto de custodia activa y trabajador, propietaria/usuaria/área y ubicación**. Cambió solo la categoría/valores del destino y su auditoría; dos snapshots conservan origen y destino.
- Cinco intentos de servicio rechazados sin mutar el activo: cambio de tipo, cambio de unidad, cambio de perfil usado, reclasificación sin requisito destino y cambio General→Computer. Las pruebas se limitaron a los fixtures.
- Filtros combinados por empresa/categoría: ámbito ficticio Total4=Libres4+Ocupados0 tras devolución; Escritorios contiene dos registros (incluido el reclasificado), Total2=Libres2+Ocupados0. No se creó un tercer estado.

## Computadoras, borradores, fotografías y DP

La suite persistente volvió a registrar dos computadoras ficticias: procesador, fabricante/modelo avanzado, RAM/módulos, dos discos, metadatos/series/posiciones y revisiones técnicas conservados. UI comprobó 32 GB y procesador avanzado del fixture técnico. Los dos borradores anteriores se reabrieron desde la interfaz **sin guardar ni finalizar**; su payload/revisión siguen intactos. Uno requiere revisar/guardar el nuevo esquema antes de finalizar y el otro sigue sin foto: no se inventó completitud.

Las **seis fotos nuevas** están confirmadas en Cloudinary como image/authenticated, con versión y carpeta `inventariocpr-pruebas/categorias-dinamicas-20261127` correctas. Se leyeron por entrega privada con SHA-256 coincidente. Además se leyeron cuatro fotos históricas con hash correcto. Anónimo recibe302 y el navegador no solicita directamente res.cloudinary.com. Visor contain y Escape anidado aprobados.

Las cuatro fotos de interfaz son fotografías ilustrativas descargadas de recursos públicos Unsplash, con procedencia en `photo-sources.json`; para Aires se usó una imagen de entorno técnico, no evidencia de una unidad física empresarial. Las otras dos son PNG sintéticos de regresión. Los registros están marcados ficticios; esta prueba demuestra almacenamiento/entrega reales, no propiedad física o cámara real.

**Data Protection:** dos claves existentes descifradas y protect/unprotect verificado en dos procesos, con C y A/B históricos. Generación automática deshabilitada en ese harness; **cero claves generadas, recifradas o eliminadas**. Sin cambios de código/configuración DP. El host web de pruebas utiliza DP efímero solo para sus cookies controladas; el llavero Neon se comprobó separadamente con proveedor EF real.

## Cifras finales y diseño

| Comprobación | Resultado |
|---|---|
| Suite completa Release, opt-ins autorizados | **99 aprobadas / 0 fallidas / 0 omitidas** |
| Matriz responsive real | **162 checks**, seis tamaños establecidos |
| Axe final | **0 violaciones** |
| Desbordamientos horizontales | **0** |
| Errores de página | **0** |
| Detector Impeccable | `[]` |
| Revisión independiente | **ship**, dos correcciones accesibles resueltas |
| Build/Publish Release | Correctos; runtime Blazor incluido |

Las 162 combinaciones son 120 de cuatro categorías×cinco estados×seis tamaños, 12 de evolución, 6 de asignación, 6 de reclasificación, 12 de movimientos/filtros y 6 de informática. Reporte agrega 35 comprobaciones funcionales distintas. Tamaños: 360×800,390×844,768×1024,1024×768,1440×900,1920×1080. Teclado/foco y tacto Chromium sintetizado aprobados. No cámara física/Safari.

La primera pasada detectó dos `label-content-name-mismatch`: acción de foto durante descarga y tarjetas móviles con metadata. Se corrigieron únicamente sus nombres accesibles en TechnicalFormPreview, sin cambiar diseño/datos. Las recapturas y revisión independiente los calificaron resueltos. El helper opt-in de fotos se adaptó a revisar la versión de esquema antes de finalizar un fixture antiguo y a usar carpeta de pruebas explícita; no se alteraron requisitos del servidor.

Capturas ignoradas: `.impeccable/review/categories-neon-<estado>-<W>x<H>.png`; resumen `categories-neon-final-results.json`. Hay vistas deliberadamente desplazadas a la sección de trabajo, no composiciones completas del inicio. Referencias: `categories-neon-escritorios-category-1440x900.png`, `categories-neon-heladeras-preview-390x844.png`, `categories-neon-aires-form-768x1024.png`, `categories-neon-escritorios-detail-360x800.png`, `categories-neon-reclassification-1440x900.png` y `categories-neon-computer-regression-1024x768.png`.

## Datos ficticios conservados para limpieza posterior

| Código de activo | ID | Foto nueva |
|---|---|---|
| `VALIDA_CAT_32DA957C_SILLAS_01` | `8e78d265-3ec5-4fb0-a192-fdbe83ba084e` | `74ee427a-728b-4fc9-ae7a-2705329c25ef` |
| `VALIDA_CAT_32DA957C_ESCRITORIOS_01` | `06abe81e-7513-4398-9426-f7ee9b7fded2` | `6d8a186f-268b-4420-b9ac-11bd73e683d9` |
| `VALIDA_CAT_32DA957C_HELADERAS_01` | `ff5624ac-735d-4915-963d-cba6135bfad2` | `2da5c643-86d8-403b-8871-80ca3d5c2221` |
| `VALIDA_CAT_32DA957C_AIRES_01` | `abe43f20-c551-4db7-84a4-521fb8dd8e9d` | `e884b16c-7365-4f7f-beb8-0c4f192cc74e` |
| `PRUEBA_0422637023fa` | `6cbd1d62-a3d3-4ba4-a799-3898049ee74f` | `4f1cd9ce-0433-4344-b65f-6352c8253640` |
| `REG_SIMPLE_META_708a1b41fbc3` | `708a1b41-fbc3-4623-8810-bc2e84f11d0a` | `7d7cbb68-5b45-427e-a70f-f8e084ae0461` |

El primer código sigue siendo SILLAS aunque su categoría final sea Escritorios; todos los generales quedaron libres después de la devolución. Las dos computadoras conservan categoría Laptop anterior y no están incluidas por prefijo VALIDA_CAT: usar los IDs de esta lista.

Totales: **55→61 activos y 21→27 fotos**, sin nuevos borradores (los dos anteriores se conservan). Cuatro categorías nuevas, 5 snapshots generales/35 valores/13 selecciones, 52 revisiones de definición adicionales (incluida una definición técnica del test persistente),36 opciones,67 operaciones auditadas y dos periodos de custodia nuevos cerrados. El contexto auxiliar creó dos empresas, departamento/área/sede/oficina y dos trabajadores ficticios; la regresión añade otro inspector y su sede/ubicación. Todos sus IDs/relaciones están en el manifiesto privado de filas añadidas.

Directorio de evidencia y respaldo con ACL restringida:
`C:\Users\jose1\AppData\Local\Temp\opencode\categories-neon-validation-20261127\`

Informes: `preflight.result.json`, `recovery.result.json`, `migration.result.json`, `postflight.result.json`, `reclassification-preservation.result.json`, `negative.result.json`, `dp-protect.result.json`, `dp-verify.result.json`, `browser-final.result.json`, `final-report.result.json`, `preservation.result.json`, `categories-neon-release.trx`. Inventario exacto: `fixture-manifest.json` (incluye public_id/version/hash), `fixture-rows.private.json` (filas/IDs de todas las adiciones), `before-reclass.json`, `photo-sources.json`. Respaldos y cookies `.private.json` no se versionan ni imprimen.

No se ejecutó limpieza. No mezclar estos seis activos con los nueve del procedimiento anterior ni borrar por prefijo/carpeta: hay snapshots/auditoría inmutables, definiciones referenciadas y catálogos compartidos. Cualquier retirada exige manifiesto actual, archivo de evidencia, recuperación ensayada y autorización separada. No borrar Laptop ni sus definiciones anteriores para retirar las dos regresiones.

El respaldo recuperado de36tablas corresponde al estado **anterior a esta migración**. Para una futura limpieza de datos actuales se necesita una nueva copia completa de40tablas y sus archivos, no restaurar ese baseline sobre escrituras posteriores. El host HTTPS temporal y PostgreSQL local quedaron detenidos; el cluster local no conserva bases inventariocpr_* de recuperación/pruebas. Los fixtures remotos permanecen intactos para revisión.

## Límites de la entrega

Validado con binario nuevo en **HTTPS local**, no en Render. Se emitieron cookies controladas a partir de la cuenta Identity existente sin pedir/usar su contraseña ni cambiar roles; la comprobación Consulta usa cookie restringida, no una cuenta nueva. No es una nueva prueba de password-login o un despliegue. La migración ya aplicada no publica código ni autoriza otra rama. El código y las dos correcciones accesibles siguen sin commit/push/despliegue.
