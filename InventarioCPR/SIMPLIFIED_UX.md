# Experiencia simplificada de inventario — implementación local01/12/2026

**Validación real posterior autorizada:**20261201144321_SimplifiedInventoryExperience **ya aplicada exclusivamente a test-migracion-inicial/br-flat-smoke-b4kdmosq**, tras respaldo recuperado. Suite114/0/0,UI84checks con Neon/Cloudinary reales y conservación de44tablas aprobadas. Commit/push autorizados condicionados a cierre Release/secretos, sin cambios Render/DP/credenciales. Evidencia exacta en `SIMPLIFIED_UX_NEON_VALIDATION.md`. El documento siguiente conserva la implementación y evidencia de la etapa local anterior; sus estados «no aplicada/no publicada» pertenecen a esa etapa.

**Implementada localmente; no publicada ni aplicada a Neon.** El objetivo es que la persona describa sus categorías y activos sin inventar claves técnicas. Se conserva la arquitectura de fichas configurables, ocho tipos, adaptadores, grupos repetibles, empresas/áreas/custodias, Libre/Ocupado, fotos e historia y expediente amplio. No se modificó Data Protection.

## Uso cotidiano

### Categorías y características

1. **Nueva categoría** pide normalmente solo el nombre; código interno generado por servidor. Después de crear abre Características.
2. **Añadir característica** abre un diálogo contextual con nombre, tipo de información, unidad si corresponde y obligatoriedad. No pide claves. Hay vista previa inmediata sin guardar activos.
3. En selecciones se escriben solo etiquetas. **Enter** añade y enfoca la siguiente opción; la última fila totalmente vacía se omite al guardar. Las opciones anteriores mantienen sus claves aunque cambien de etiqueta.
4. Grupos: tipo Grupo, campos hijos por nombre y opción Permitir varias filas. Servidor genera claves de raíz/hijos/opciones; mantiene OccurrenceId estable de las filas y snapshots históricos.
5. **Configuración avanzada** agrupa ayuda, actividad, límites y cantidades; identificadores existentes son información de consulta, no campos obligatorios del trabajo normal.
6. **Editar** utiliza el mismo diálogo, con foco inicial, acciones Guardar/Cancelar visibles y restauración de foco. Cancelar, navegar a otra categoría/biblioteca o abandonar datos pendientes pide confirmación; no guarda automáticamente. Cambiar de sección con datos de categoría pendientes permite conservarlos o descartarlos explícitamente y recarga lo persistido al descartar.
7. **Duplicar ficha** pide solo el nombre de la copia; copia configuración/prefijo, nunca activos, valores, fotos o custodias.

### Códigos de activos

- Nuevos: **Automático** por defecto. La vista dice «Se asignará al guardar»; explorar o ir al siguiente paso no reserva códigos ni crea activos.
- Si ya existe etiqueta patrimonial, elegir **Manual** e introducirla; se conserva exactamente su escritura, incluido `EQ_1`.
- El prefijo opcional por categoría se configura en Datos → Configuración avanzada. Si no existe, se usa `Inventory:DefaultCodePrefix`, actualmente `EQ`. Los ejemplos SIL/ESC/HEL son decisiones del catálogo, no categorías programadas.
- Número con ancho mínimo cinco y crecimiento sin truncamiento: `PREFIJO-00001`. Se asigna al **guardar el borrador**, con su mismo ID de reintento; no se calcula en el navegador ni con COUNT+1.
- Un código automático ya asignado se conserva al retomar el borrador, cambiar el prefijo o reclasificar el activo. Empresas y custodias no renumeran activos. Los códigos de definitivos se muestran de solo lectura en el formulario.
- Puede guardarse un borrador manual sin código o sin nombre. Para avanzar a sus características solo hace falta elegir categoría; nombre/código y requisitos específicos se exigen al finalizar, junto con la **foto principal real confirmada**.
- **Guardar borrador**, **Guardar cambios**, **Finalizar registro** y **Cancelar** tienen acciones separadas. Abrir fotos desde un formulario pendiente indica explícitamente que guarda; un borrador ya guardado ofrece **Ir a fotografías** sin otra escritura implícita. El pie muestra qué falta para finalizar.

No se implementó impresión de etiquetas. La reserva permanente impide reutilizar códigos retirados para otro activo; conservar esta tabla incluso en una limpieza excepcional de fixtures.

### Biblioteca y móvil

- Biblioteca con búsqueda/filtro, nombre, tipo, unidad, opciones, ayuda y categorías que utilizan el elemento. Versión/código quedan secundarios; no se fusionan identidades por coincidencia de nombre.
- Dos elementos llamados Color pueden ser diferentes; al agregarlos a la misma ficha se resuelve la colisión de claves sin sobrescribir uno con otro. Adaptadores ya activos o identidades ya vinculadas se indican «Ya está en esta ficha».
- En celular se ve primero categoría seleccionada + **Cambiar categoría**; buscador/catálogo se abren cuando hacen falta. Nueva categoría queda en el flujo normal; la barra seleccionada es compacta. La ficha no queda debajo de todas las tarjetas.
- Diálogo de edición a pantalla completa en móvil, acciones persistentes; en escritorio editor y preview en columnas. Registro rápido aprovecha hasta850px de alto, con un único cuerpo desplazable; expediente mantiene la ventana amplia.
- No se muestran textos de Marca/Modelo/RAM/discos vacíos cuando no corresponden. Datos reales anteriores conservados siguen consultables en su historia; no se borran al ocultar un bloque. El detalle se llama «Detalle del activo» y la sección «Características».
- Enteros sin ceros decimales; decimales de lectura con coma y hasta la precisión permitida sin ceros innecesarios; capacidades incluyen unidad. PostgreSQL conserva sus tipos/precisión. Errores escalares aparecen junto al control; el servidor sigue siendo autoridad. Errores de prefijo se muestran en su campo avanzado.

## Persistencia y concurrencia

Migración nueva **`20261201144321_SimplifiedInventoryExperience`**, SQL revisable `Infrastructure/Persistence/Migrations/SimplifiedInventoryExperience.review.sql`, **solo preparada y probada en PostgreSQL loopback**. Es necesaria para un prefijo por categoría y numeración durable. No se alteraron migraciones ya aplicadas ni los contextos de Identity/DP.

- `equipment_categories.AssetCodePrefix`, nullable, sin asignar prefijos a categorías por nombre.
- `asset_code_counters`: una fila por prefijo, `LastValue bigint`. UPSERT atómico con lock de fila; SQL devuelve el número. Una migración inicializa la marca desde sufijos numéricos existentes y los códigos manuales posteriores la elevan, nunca la reducen. No se usa cantidad de activos.
- `asset_code_reservations`: código normalizado como PK global y EquipmentId. Sin FK a equipment, intencionadamente: retirar el expediente no libera el código. Backfill de todos los códigos existentes, sin cambiar su escritura.
- Tres triggers: cualquier escritor de código manual/automático participa en la reserva; reservas inmutables; contadores monotónicos sin DELETE. Ambos tipos de escritor toman contador antes de reserva para evitar invertir el orden de locks. La unicidad normalizada de equipment permanece.
- Un manual `EQ-20000` hace que el próximo automático del prefijo sea `EQ-20001`; un manual inferior no reinicia el contador. Código reservado para otro ID se rechaza. `~BORRADOR-…` queda reservado al mecanismo interno de borradores.
- Claves de configuración: generación de servidor bajo locks transaccionales, restricciones únicas existentes, claves legibles con sufijos ante colisiones y códigos internos CAT/LIB basados en identidad estable. Se clona el comando antes de asignar claves para conservar reintentos idempotentes; renombrar no regenera identidades ni referencias anteriores.
- Down solo admite una base vacía sin reservas/contadores/prefijos; con datos se detiene. No es un procedimiento de reversión remota ni una autorización para borrar las reservas.

SQL SHA-256: `751111074308085BAD626A64E31646E1845B9E75E01C7B3ABC8975C42B13266D`. Otro despliegue necesita autorización y preflight propios; este binario **no debe publicarse contra un esquema sin esta migración**.

## Pruebas y recorridos reales

Suite Release local: **104 aprobadas /0 fallidas /10 omitidas de114**, siete casos nuevos en `SimplifiedExperienceTests`. Los diez opt-ins remotos quedaron deshabilitados: no se afirma114/0/0 ni se suman resultados históricos107/0/0 de otra versión.

Casos nuevos: nombres sin claves y reintentos; estabilidad al renombrar; grupos/biblioteca/copia sin claves; identidades homónimas sin fusión; veinte altas concurrentes en dos categorías; prefijos y reservas retiradas; marca de agua con manual alto y carrera manual/automático; upgrade que conserva `EQ_1`, continúa desde `EQ-00047`, compara el SQL con EF y ejecuta **el propio archivo dos veces**; foto todavía obligatoria. Los tests de migraciones anteriores se preparan desde su esquema previo en bases desechables, sin intentar un downgrade de una base con reservas.

### Trabajo de navegador, no solo Axe

Chrome visible, HTTPS local7471, PostgreSQL17 loopback y cuentas Identity ficticias. Fotografía PNG sintética procesada/subida/confirmada mediante los servicios de fotos y almacenamiento en memoria. **No Neon/Cloudinary reales en esta fase**. Se actuó por los formularios, sin insertar categorías/campos/activos desde el harness.

Los recorridos se completaron en1440×900 y390×844:

1. Crear categoría solo por nombre.
2. Añadir cinco características sin identificadores técnicos.
3. Crear opciones de selección con etiquetas y Enter.
4. Editar una característica existente, conservar identidad y probar Cancelar con conservar/descartar.
5. Duplicar ficha solo por nombre, sin activos ni valores.
6. Registrar/finalizar activo con código automático y foto.
7. Registrar/finalizar otro con código manual y foto.
8. Guardar/cerrar/recuperar borrador antes de finalizar.
9. Repetir la secuencia en pantalla móvil; se comprobó adicionalmente navegación por toque sintetizado.
10. Abrir expediente y comprobar ausencia de Marca/Modelo/RAM ajenos a la ficha.

Pasadas finales, sin reintentos contabilizados: **43clics,21entradas de texto,7selecciones y0identificadores internos escritos**, tanto escritorio como móvil, para el recorrido completo con dos activos. Los números incluyen editar, cancelar una edición de prueba y configurar un prefijo opcional; no son tiempos de un trabajador ni una medida absoluta de productividad.

Además: biblioteca creada por nombre, dos Color de tipos distintos, búsqueda/filtro, ambos vinculados sin sobrescritura, grupo reutilizable con dos hijos sin claves y dos filas en preview, Consulta sin escritura, explorar registro sin crear activos y descartar cambios restaura la versión persistida. Registro completo automático/manual avanza al paso2 con nombre/código pendientes, sin guardar; el requisito de foto/finalización queda en servidor.

### Comparación equivalente anterior/posterior

Se compiló una copia aislada de **c29a50a**, con otro PostgreSQL local desechable/HTTPS7473 y el mismo patrón de Identity/fotos. En ambos se hizo exactamente: crear categoría, cinco campos, dos opciones, editar un campo, ver preview y duplicar. No se comparó el recorrido nuevo completo contra un recorrido anterior parcial.

| Medida del mismo recorrido | Anterior | Actual | Cambio |
|---|---:|---:|---:|
| Clics |21|18|−14%|
| Entradas de texto manuales |20|11|−45%|
| Selectores |4|4|Sin cambio|
| Identificadores internos escritos |9|0|−100%|
| Total de clics + entradas + selectores |45|33|−27%|
| Editor al editar, fuera del viewport (escritorio) |677px|0px|Ya abre a la vista|
| Editor al editar, fuera del viewport (móvil) |783px|0px|Ya abre a la vista|
| Inicio de ficha móvil en esa comparación local |907px|475px|−48%|

Los catálogos locales de comparación son pequeños. En el recorrido remoto original con fixtures, el editor móvil estaba eny2175px; la pasada nueva principal estaba eny537px. Esa reducción contextual no sustituye la comparación equivalente de arriba ni prueba una velocidad de red superior. El trabajo de reordenar campos conserva Subir/Bajar accesibles; no se presenta como edición masiva nueva.

## Capturas y revisión Impeccable

**62 comprobaciones únicas estado/viewport**:14de los dos recorridos,42de7superficies×6tamaños y6de casos finales. Tamaños360×800,390×844,768×1024,1024×768,1440×900y1920×1080. Axe0, overflow horizontal0, errores de página0 en esas pasadas. No equivalen a certificación completa de accesibilidad, Safari, cámara física o hardware táctil.

Impeccable context/craft-floor consultados; detector de seis fuentes Razor devolvió `[]`. Revisión fresca identificó y se corrigieron: cabecera móvil demasiado alta; reglas CSS posteriores que mantenían corto el registro rápido; texto informático en detalle; paso Siguiente que aún exigía código antes de asignarlo. Revisor delta: **ship, P1/P2 resueltos**. Diálogo rápido medido850px en1440×900. También se corrigió una carrera al cargar la ficha/preview: no se habilitan acciones antes de completar datos, y la recarga de auditoría no reinicia filas de preview después de interactuar.

Capturas locales ignoradas en `.impeccable/review/`:

- `ux-desktop-option-editor.png`, `ux-mobile-option-editor.png`.
- `ux-mobile-preview.png`, `ux-matrix-category-preview-360x800.png`.
- `ux-matrix-library-search-1440x900.png`, `ux-matrix-library-search-390x844.png`.
- `ux-matrix-group-editor-1440x900.png`, `ux-matrix-repeated-group-preview-390x844.png`.
- `ux-final-quick-dialog-height-fixed.png`.
- `ux-final-full-automatic-step2-390.png`, `ux-final-full-manual-step2-1440.png`.
- `ux-desktop-auto-detail.png`, `ux-mobile-manual-detail.png`.
- `ux-compare-before-mobile.png`, `ux-compare-after-mobile.png`.
- Agregado `ux-simplified-results.json`.

Evidencia externa: `C:\Users\jose1\AppData\Local\Temp\opencode\simplified-ux-20261201`: TRX `simplified-ux.trx`, `desktop.result.json`, `mobile.result.json`, `matrix.result.json`, `final-checks.result.json`, cuatro `compare-*.json`, `final.result.json`. La copia anterior está en `simplified-ux-before-20261201`. Algunos primeros intentos del harness necesitaron esperas explícitas a cambios de sección; no se suman como pasadas ni se presentan como datos reales. Todos los fixtures de esta fase son locales desechables.

## Estado de entrega

Código y migración quedan en worktree, **sin commit/push/despliegue**. No se borraron datos/fotos de validaciones remotas anteriores ni se cambió Render, production, secretos o Data Protection. La categoría Llaves y cambios remotos de la revisión previa son históricos; esta implementación se ensayó en bases locales independientes.

Build Release sin errores/advertencias y Publish Release correctos,193archivos, incluidos Blazor, `form-ux.js` y SkiaLinux, sin certificados privados/.env/secrets/configuración Development. Modelo EF sin diferencias posteriores a la migración preparada. `git diff --check` pasó; migración ConfigurableCategoryForms aplicada anteriormente y código Data Protection sin diferencias. El escaneo de archivos no encontró secretos reales nuevos; sus avisos genéricos eran placeholders/documentación y una variable de código existentes. No se ejecutó Docker/Linux.

Al cerrar se detuvieron HTTPS7471 y7473 y PostgreSQL local5432; se verificaron **cero bases `inventariocpr_*` restantes** en ese cluster local. Las bases desechables de los recorridos se eliminaron por el harness; capturas/TRX/resultados quedan conservados fuera de Git o en la carpeta de revisión ignorada. No se cerró ni modificó la sesión remota del titular para esta implementación.

La activación remota futura requiere autorización específica para esta migración y luego para publicación, con respaldo/recuperación y conservación. No ejecutar automáticamente migraciones al arrancar. Mantener los códigos reservados aun si se autoriza retirar fixtures; no vaciar contadores como mecanismo de limpieza.
# Fase inicial de actualización visual local —03/12/2026

Las reglas históricas inferiores de altura850px y duplicación de Cerrar/Cancelar se sustituyeron por la corrección de `REGISTRATION_LAYOUT_REVIEW.md`: altura intrínseca, controles consistentes, Siguiente primario y finalización solo al final del completo, renderer/preview compactos. Categorías/códigos/borradores/fotos/historia conservados. Suite local112/0/10 y122checksUI; aquella fase no usó servicios remotos ni hizo migraciones nuevas/commit/push. **Después el usuario aprobó las comparativas y autorizó publicar tras Release/secretos**, con18checks dirigidos de acabado y revisión Impeccable ship. El informe enlazado documenta el cierre vigente; el resto conserva evidencia histórica.
