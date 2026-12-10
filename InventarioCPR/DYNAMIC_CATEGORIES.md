# Categorías dinámicas y características personalizables

**Extensión 10/12/2026:** las categorías admiten subcategorías; ver `SUBCATEGORIES.md`.

**Corrección posterior 2026-11-30:** la versión de este documento imponía campos mediante Computer/General y no cumplía la autonomía completa solicitada. `CONFIGURABLE_FORMS.md` y `CONFIGURABLE_FORMS_SCHEMA.md` reemplazan esa regla: nuevas categorías vacías, biblioteca/bloques/grupos seleccionables, mismos controles en preview/captura y guardado parcial conservador. La migración anterior se conserva; ConfigurableCategoryForms ya aplicada solo a test-migracion-inicial y validada107/0/0+132checksUI. Evidencia en `CONFIGURABLE_FORMS_NEON_VALIDATION.md`; código aún sin publicar. El contenido siguiente describe la primera versión y sus pruebas históricas.
**Implementación y validación real autorizada, 27 de noviembre de 2026.** La migración base ya está aplicada exclusivamente en test-migracion-inicial. Crear categorías, características y opciones **no requiere código ni nuevas migraciones**. Se crearon cuatro categorías y activos generales desde UI con Neon/Cloudinary reales; suite Release99/0/0 y162checks responsive aprobados. Evidencia/fixtures/recuperación en **DYNAMIC_CATEGORIES_NEON_VALIDATION.md**. Sin cambios de production/DP ni commit/push/despliegue.

## Funcionalidades implementadas

- Ruta **`/categorias`** en navegación. Administrador y Sistemas administran; Consulta solo lee. El formulario común de activos no permite modificar definiciones administrativas.
- Categorías con código único estable, nombre, descripción, icono del conjunto seguro `AppIcon`, perfil General/Computer, actividad y revisión concurrente. Conteos separados de definitivos y borradores. Las categorías se desactivan, no se eliminan.
- **Características de la categoría**: nombre, clave estable, ayuda, unidad, tipo, obligatoriedad, orden y actividad. Botones Subir/Bajar accesibles y edición del orden. No hay diseñador de páginas, fórmulas ni JavaScript introducido por usuarios.
- Ocho tipos: texto corto/largo, entero, decimal, fecha, Sí/No, lista y selección múltiple. Mínimo/máximo para números y longitud máxima para textos, comprobados en servidor. Opciones con clave, etiqueta, actividad y orden.
- **Vista previa** de las características guardadas mediante el mismo componente del registro. No guarda activos. En Computer se describe la ficha informática adicional; no se duplica esa ficha en la vista previa.
- Registro rápido/completo y filtro de inventario consultan categorías por ID. Las nuevas aparecen al abrir el registro, sin recompilar. No se precargaron categorías ni empresas empresariales de ejemplo.
- **Ver expediente sigue en ventana amplia**. Sus características e historia son consultables; General no muestra informática y Computer conserva el formulario técnico completo.

## Cómo usarlo

1. **Categorías → Nueva categoría**: código, nombre, descripción opcional, icono y perfil General o Computer. Guardar.
2. **Características → Añadir característica**: por ejemplo `capacidad`, etiqueta «Capacidad», Decimal, unidad «litros». Configurar límites en «Orden y validaciones opcionales» si corresponde.
3. Para listas, añadir claves/etiquetas. Desactivar opciones en vez de reutilizar sus claves con otro significado. Las omitidas por un cliente se conservan como inactivas.
4. Revisar **Vista previa**; obligatorias y opcionales se distinguen.
5. En **Inventario → Nuevo activo** o **Registro rápido**, seleccionar categoría. Completar datos generales y los campos de categoría/perfil. «Completar características y ficha» amplía el registro rápido sin exigir todos los requisitos en la primera pantalla.
6. Guardar borrador aunque falten requisitos o haya valores por corregir. Confirmar una fotografía principal, guardar cambios y **Finalizar registro**. El servidor comprueba categoría, esquema vigente, valores y foto real del mismo activo.

Marca/modelo/serie ya son generales; procesador/RAM/discos pertenecen a Computer. Los identificadores/rótulos usuales de esos campos están reservados para evitar duplicaciones; no crear alias para representarlos otra vez.

Propietaria, usuaria y área administrativa continúan en la clasificación de **Asignaciones**, independiente de custodia. No se creó un segundo editor empresarial ni se cambian relaciones al seleccionar categoría. Sede/ubicación, condiciones, fotos y observaciones conservan el flujo actual.

## Evolución e historia

- Identidad lógica: **CategoryId + Key**; cada revisión tiene su propio Id/Revision. Las opciones conservan clave lógica e ID por revisión.
- Nombre/ayuda/límites/orden/actividad generan revisiones. Tipo/unidad de una clave no cambian: crear otra característica. No hay conversiones automáticas ni sustitución de claves.
- Un nuevo obligatorio se exige para **finalizar altas nuevas** y al reclasificar al destino. No invalida ni bloquea otras ediciones de definitivos anteriores.
- Un valor existente no modificado conserva su definición/opción anterior aunque se reduzcan límites o retiren opciones. Cambiarlo exige cumplir la definición vigente. No se recortan textos ni ajustan números pasados automáticamente.
- Desactivar una característica conserva valores/historia y deja de ofrecerla en el formulario activo; no permite modificarla silenciosamente desde un DTO.
- «No» booleano y cero numérico son valores, no ausencia. Fecha es un `date`, sin hora inventada. Opcionales vacíos no fabrican hechos.
- Snapshots tipados inmutables con actor Identity, UTC y motivo. Cambios administrativos/reclasificación se auditan en `equipment_operations` con recibo idempotente.
- Revisiones esperadas y locks detectan concurrencia. Si cambió el esquema, reabrir/revisar y guardar el borrador sin perder ID/fotos.

Límites: hasta 100 características y 100 opciones por característica, incluidas inactivas históricas; claves hasta 80 caracteres; texto corto hasta 500, largo hasta 8000; números hasta 14 dígitos enteros/cuatro decimales. El borrador conserva el límite previo de 65.536 caracteres de JSON: no se trunca contenido para hacerlo caber. Los límites individuales pueden ser más estrictos. El perfil de una categoría utilizada se conserva; General es predeterminado y Computer explícito, nunca inferido del nombre.

## Reclasificación compatible

Desde **Ver expediente → Técnica → Cambiar categoría con revisión de compatibilidad**: elegir destino, revisar código/origen/explicación, completar requisitos destino y motivo y confirmar. No se copian valores por coincidencia de etiquetas.

Se conserva **ID y código del activo**, empresa/área, custodio/periodos, fotos, observaciones y revisiones técnicas. Los valores del origen quedan en snapshots. Para un modelo comercial ligado a categoría se conserva marca/nombre y referencia anterior, creando/reutilizando correspondencia en el destino sin alterar el catálogo de origen.

Alcance: definitivo, destino activo, **mismo perfil** y sin `TechnicalAttributeValue` histórico que requiera mapeo explícito. General↔Computer se bloquea; también atributos técnicos históricos sin correspondencia. La vista previa explica el bloqueo. No se anuncia conversión universal de perfiles.

Código/ID no cambian ni se generan códigos patrimoniales por categoría. La clave interna de borrador sin código mantiene el comportamiento previo y no se convierte en código definitivo.

## Migración y compatibilidad

Esquema: **`DYNAMIC_CATEGORY_SCHEMA.md`**. Migración **`20261127183955_DynamicAssetCategories`**, posterior a CompaniesAndEquipmentCustodies, aplicada solo a la rama autorizada; SQL conservado en `Infrastructure/Persistence/Migrations/DynamicAssetCategories.review.sql`.

Es aditiva: conserva tablas/IDs/códigos del activo, categorías, técnica, atributos ocultos, RAM, discos, fotos y custodias. Categorías antiguas reciben código administrativo `CAT-<GUID>`, sin cambiar ningún código de activo. No se crean valores ni revisiones históricas ficticias.

El diccionario antiguo queda **solo como resolvedor de compatibilidad**; nuevas categorías/UI usan ID. Clave desconocida no se convierte en Otros. Borradores antiguos sin payload rehidratan sus hechos persistidos. La rama autorizada tiene el esquema compatible; otros destinos siguen sin verificar. El arranque no migra; Data Protection no cambia.

## Cantidades

**Un registro por activo con custodio, foto o movimiento propio.** Veinte sillas trazables son veinte activos con códigos confirmados. No se incorporó cantidad editable, stock, reparto parcial ni reservas de almacén. Un lote futuro necesita reglas de desglose/trazabilidad; no sustituir veinte custodias por una cifra.

## Historia de pruebas locales iniciales

**Release: 89 aprobadas, 0 fallidas, 10 omitidas, de 99**, incluidos diez casos nuevos de `DynamicCategoryTests`, catorce de asignaciones y regresiones PostgreSQL de registro/DP. Las diez omitidas requieren Neon y no se habilitaron.

Cobertura: ocho tipos y recuperación en nuevo contexto; límites/rechazos; falso booleano; listas/multiselección; requisitos sin bloqueo retroactivo; inactividad y límites nuevos sin reescribir pasado; orden, permisos, auditoría, idempotencia/concurrencia y protecciones SQL; General sin ficha informática; Computer con discos/RAM/revisiones; actualización desde esquema anterior preservando atributos técnicos ocultos, series y posiciones; reclasificación conservando código, empresa, foto y **custodia activa**. SQL idempotente probado dos veces; EF sin cambios de modelo pendientes; build/publish Release correctos con boot Blazor.

**Navegador: 60 checks = 54 de nueve estados + 6 de reclasificación**, en 360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080; **Axe0/overflow0/errores0**. UI: crear categoría y ocho tipos/límites/opciones, ordenar, previsualizar, guardar borrador, exigir foto, procesar/subir PNG, finalizar/reabrir valores y desactivar característica. Sistemas administra, Consulta no escribe; tacto Chromium sintetizado aprobado. Reclasificación end-to-end: previsualizar, completar requisito destino, confirmar, conservar código/valores de origen y foco dentro del expediente.

Evidencia ignorada por Git: `.impeccable/review/categories-browser-results.json`, `categories-reclassification-results.json` y `categories-<estado>-<ancho>x<alto>.png`. Referencias:

- `categories-category-editor-1440x900.png`
- `categories-preview-390x844.png`
- `categories-general-form-768x1024.png`
- `categories-wide-detail-1920x1080.png`
- `categories-computer-preserved-1024x768.png`
- `categories-reclassification-390x844.png`

Las capturas de trabajo usan scroll; no se presentan como composición completa del inicio. Imagen sintética, PostgreSQL/Identity reales **locales/desechables**, imágenes en memoria con procesamiento real de PNG/metadatos, no Cloudinary real. La custodia activa preservada al reclasificar se verificó en tests relacionales; el cambio web se verificó sobre el fixture local. No cámara física, Safari ni Render desplegado.

Impeccable cargado/contexto consultado, detector `[]`, revisor independiente **ship** en alcance fuentes/capturas; documentador confirmó tokens CPR sin cambios y actualizó prosa/etiquetas DESIGN.md. Se corrigieron nombre accesible del menú móvil, ancho del renderer en fieldset y controles que se habilitaban antes de la conexión interactiva de Blazor. El revisor calificó resuelta esa corrección y aprobó el delta de reclasificación. El script corrigió sincronización/selectores y completó las pasadas finales 54+6.

TRX/harness externo: `C:\Users\jose1\AppData\Local\Temp\opencode\dynamic-categories\`, sin cargar User Secrets. Sidecar Impeccable previamente desfasado conservado, sin regenerarlo ni actualizar la herramienta.

Al cerrar se detuvieron el host HTTPS local y PostgreSQL de validación; la consulta de bases `inventariocpr_*` del cluster nuevo devolvió cero filas. Solo se eliminaron bases aleatorias de prueba creadas por esta fase. Se conservaron capturas, informes y SQL; no se limpiaron datos o imágenes remotas. `git diff --check` pasó (avisos informativos LF/CRLF de Git).

Las cifras y capturas de esta sección describen la fase local anterior. La validación posterior con datos/archivos remotos reales,162checks y99/0/0 se conserva separada en `DYNAMIC_CATEGORIES_NEON_VALIDATION.md` y no convierte estas imágenes simuladas en pruebas Cloudinary.
