# Asignaciones prácticas y catálogos contextuales

**Validación real autorizada, 03/12/2026:** migración aplicada únicamente en la rama de pruebas, suite **122 aprobadas / 0 fallidas / 0 omitidas**, recorridos sobre Neon/Cloudinary reales y revisión final completados. Publicación a `main` autorizada tras las comprobaciones; el SHA se acredita con Git tras el push, no con este encabezado. Las secciones locales inferiores conservan su evidencia histórica separada. Sustituye las reglas anteriores que exigían organización completa e inspección en toda entrega; no crea estructuras genéricas ni reescribe hechos anteriores.

## Validación real — 03/12/2026

### Destino y migración ejecutada

Exclusivamente `test-migracion-inicial` / `br-flat-smoke-b4kdmosq`, endpoint `ep-raspy-dream-b476uukh`, base `neondb`, TLS VerifyFull. Preflight: siete migraciones Inventory aplicadas y una sola pendiente, ContextualAssignments; Identity/DP al día y modelo coincidente. Baseline de **44 tablas / 1437 filas**. Aplicación transaccional del único SQL autorizado, comprobación de ausencia de cambios concurrentes y conservación de las filas anteriores. Postflight independiente: **8 Inventory + 1 Identity + 1 DP, cero pendientes**, cuatro columnas nullable e índice filtrado presente. No volver a ejecutar ni editar esta migración aplicada.

SQL archivo SHA-256 `0E393C1C07DAD29CB3C695BC8D7F9FAF04C0C0218D8798EA642D7F5521D9348D`; contenido ejecutado sin BOM `F0B50DD668221FAA1D4C0ABAA36A2E02FE9FCFE124328EFFA9BEA41734142BAA`. No se hizo backup completo ni recuperación ensayada: excepción explícita del usuario mientras todos los datos sean ficticios. Los fingerprints verifican conservación, **no constituyen un respaldo restaurable**. La excepción no cubre production ni datos empresariales reales.

### Suite y recorridos

`dotnet test InventarioCPR.slnx -c Release --no-restore`, con cuatro opt-ins PostgreSQL local y cuatro opt-ins remotos autorizados: **122/0/0**, incluidos los diez casos remotos antes omitidos. Una revisión final detectó que el área elegida se persistía por ID pero podía faltar su nombre en el nuevo snapshot de custodia. Se reprodujo localmente, se corrigió la navegación del área antes de construir el snapshot y se reforzaron regresiones para asignar/cambiar/retirar área sin reescribir historia. **Suite completa repetida justificadamente:122/0/0 final** (`contextual-neon-release-final.trx`). Dos fixtures/fotos adicionales de suite se conservan; no se repararon snapshots históricos de prueba ni se repitió por rutina.

Cinco activos ficticios definitivos creados desde Registro rápido en UI, código automático y foto sintética PNG subida/confirmada realmente en Cloudinary. Dos recorridos visibles, escritorio y móvil: empresa contextual; validación sin responsable sin cambios parciales; persona sin área/departamento; selección automática y confirmación conjunta; usuaria distinta y área sin departamento; transferencia/devolución con historia y sin inspección inventada; nueva asignación a persona existente; reapertura conservando empresas distintas. Cada recorrido instrumentó 17 clics, 5 entradas y 2 selecciones, incluyendo preparación/errores deliberados del guion; **no comparar ese total con la medición equivalente de 5 clics inferior**.

Carrera remota separada: cuatro solicitudes sobre el quinto activo, exactamente un ganador, una revisión y una custodia, clasificación coincidente con su custodio y reintento idempotente. No se instalaron triggers de fallo en Neon; la prueba de fallo SQL posterior a UPDATE/INSERT y rollback pertenece al harness local histórico.

**102 comprobaciones estado/viewport actuales**: 60 de los dos recorridos, 36 suplementarias y 6 del delta final. Tamaños 360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080. Sin violaciones Axe detectadas, overflow horizontal ni errores de página. Suplemento: diálogo y nombres largos, búsqueda vacía/recuperación, inventario tabla/tarjetas, expediente modal amplio/foto privada cargada, categorías/biblioteca en lectura; Tab/Shift+Tab, Escape, descarte, foco al cerrar, Consulta sin escritura y tacto sintetizado. Espacio disponible reducido 390×500 mantiene acciones visibles/no obstruidas y alturas ≥44px; **no es un teclado virtual físico**. Este muestreo no certifica todos los estados de todos los módulos.

Impeccable cargado con contexto y referencias aplicables; revisión independiente **ship**, dos P2 corregidos y delta **ship**: error de responsable desaparece al corregirlo por selección manual/contextual, nombres completos de área/inspector/organización con wrap. Corrección adicional verificada: recordar foco del botón antes de deshabilitar el formulario para abrir el catálogo, restaurarlo al cancelar o reutilizar existente. El delta no creó nuevos registros. Axe conserva reglas incompletas en algunos estados (`color-contrast`, `aria-prohibited-attr`): no son violaciones confirmadas ni una certificación completa de accesibilidad. No se certifican Safari, dispositivo/cámara/teclado físicos, Docker/Linux ni el nuevo SHA Live de Render.

### Conservación y manifiesto

Verificación final: **44 tablas anteriores conservadas**, contadores monotónicos e Identity/security/historiales previos exactos. **83→92 activos y 38→47 fotos**: nueve activos/nueve fotos nuevos, cinco UI y cuatro de las dos ejecuciones de suite. Catálogos nuevos: cuatro empresas, seis personas (cuatro UI/dos suite), dos áreas y una categoría; siete periodos de custodia y veinte operaciones nuevas, todos identificados en el manifiesto. Fotos reales `image/authenticated`, versión/bytes/SHA-256 contrastados; todas las nuevas altas definitivas tienen principal. Carpeta `inventariocpr-pruebas/asignaciones-contextuales-20261203`; prefijo UI `VALIDA_CTX_C1AF1B52`. Conservar también los fixtures de regresión fuera de ese prefijo.

Evidencia externa privada: `C:\Users\jose1\AppData\Local\Temp\opencode\contextual-neon-20261203`, con `contextual-neon-release.trx`, resultados preflight/migración/postflight/carrera/conservación, `fixture-manifest.json` (IDs, fotos, versiones y hashes), resultados desktop/mobile/interactions/delta y guiones. No versionar cookies, fingerprints privados, secretos ni manifiestos operativos. Capturas ignoradas `context-neon-*` en `.impeccable/review/`.

Render: health204/acceso200/Blazor200 y token antiforgery público descifrado con llavero existente, ApplicationName `InventarioCPR`, certificados C+A/B, conexión DP read-only y generación automática desactivada; **cero escrituras de claves**. Contrato runtime sin nuevas variables obligatorias ni cambios de configuración Render/credenciales/DP. Esto prueba compatibilidad, no exportación de valores privados ni el SHA Live de un nuevo despliegue. El push puede activar Auto-Deploy existente; no se cambia ni se ejecuta deploy manual.

### Cierre Release y servicios de validación

Build Release **0 errores/0 advertencias**; Publish Release **195 archivos**, boot Blazor, script de foco actualizado y Skia Linux incluidos, sin certificados privados/secrets/.env/Development ni artefactos de validación. EF `has-pending-model-changes` mediante contexto design-only sin conexión: sin cambios de modelo. Comparación exacta de254archivos de texto con ocho secretos locales: cero coincidencias; cuatro avisos de patrones revisados son placeholders `.invalid`, ejemplo de URL y acceso a variable `password`, no credenciales. Detector de fuentes Impeccable sin hallazgos (escaneo regex, no sustituye revisión del render). Código runtime/DP/Cloudinary y migraciones anteriores aplicadas sin diferencias. `git diff --check` correcto.

HTTPS7485 y PostgreSQL local55441 detenidos; cero bases locales `inventariocpr_*` restantes antes del cierre. Evidencia externa/capturas conservadas y ninguna limpieza de datos/fotos remotos. Publicación Git autorizada de código, migración, tests y Markdown; excluir material ajeno `design_referencias/` y artefactos privados. SHA se informa tras comprobar igualdad entre HEAD y `origin/main`. Revisión staged de whitespace: única excepción intencional, línea vacía final del SQL generado por EF, conservada para no editar el script aplicado/hashes; las demás comprobaciones pasan.

## Flujo principal

**Activo → Empresa → Responsable → Confirmar.** Al seleccionar un definitivo Libre se abre la asignación. No hay que pulsar Guardar clasificación y después Confirmar operación para una misma entrega.

- Empresa propietaria opcional, casilla **La empresa usuaria es la misma que la propietaria** y responsable. Desde 07/12 no se pide área: el activo toma la del responsable (`EFFECTIVE_AREA.md`). Fecha/hora actuales predeterminadas, almacenadas y etiquetadas en UTC.
- La casilla empieza marcada si no existe usuaria distinta. Si ya hay propietaria/usuaria diferentes, abre desmarcada conservando ambas. Abrir el formulario no guarda ni modifica relaciones. Desmarcar permite elegir/crear otra usuaria; no transmite propiedad ni cambia al custodio por sí solo.
- Crear/Editar junto a empresa propietaria, usuaria, responsable, área e inspector. El departamento se crea/edita junto al selector opcional de departamento dentro del área. Las personas que inspeccionan reutilizan StaffMember, sin cuenta Identity.
- Los diálogos son compactos, con foco, Guardar/Cancelar y aviso de cambios pendientes. Para persona→área→departamento se reutiliza **un único diálogo**, conservando el borrador del nivel anterior, nombre y elecciones. No se acumulan formularios dentro de formularios.
- Al guardar se selecciona la entrada nueva o editada. **El catálogo queda guardado explícitamente aunque después se cancele la asignación**; el mensaje lo explica. Si falla la asignación, no se intenta borrar esa creación deliberada.
- Avisos de posibles nombres duplicados, opción Usar existente y confirmación para personas/áreas homónimas. No se fusionan nombres ni se habilita automáticamente a una persona existente que no podía recibir activos. IDs y código de personal siguen distinguiendo personas.
- Datos menos habituales: modalidad compartida/oficina, nota y conciliación. Clasificar sin entregar sigue en **Otras operaciones → Cambiar solo empresa o área**.
- En celular las acciones de confirmación permanecen visibles. Los nombres seleccionados se repiten completos y con ajuste de línea debajo del selector nativo; errores de campo locales y errores de operación junto a Confirmar, con foco y desplazamiento al error.

## Organización y elegibilidad

Una persona activa y habilitada puede recibir activos con AreaId nulo. Un área activa puede tener DepartmentId nulo. La creación cotidiana de responsable pide nombre completo; la organización y el código de personal son opcionales. La habilitación se inicia activada en la creación contextual de responsables, pero no se cambia silenciosamente para personas anteriores; la creación contextual de un inspector no la activa.

Si posteriormente se completa el área/departamento o se renombra la persona, el periodo de custodia conserva el contexto que realmente se conocía al asignar. Un snapshot sin área/departamento permanece nulo; no se rellena retroactivamente con la organización posterior. El resumen actual puede mostrar la ficha actual de la persona sin cambiar su custodia ni su historia. Desactivar una persona no devuelve sus activos.

Los nuevos vínculos a organización deben apuntar a entradas existentes/activas. Conservar un vínculo organizativo anterior, incluso archivado, no impide editar otro dato de la persona. La elegibilidad de recepción depende de la persona activa/habilitada, no de completar su jerarquía. No se usan inspectores anteriores como custodios por inferencia.

## Inspección opcional y veraz

Asignar, transferir y devolver **no requieren inspección formal por defecto**. Sin inspección no se atribuye ninguna persona, no se crean EquipmentInspection ni condiciones nuevas y no se borran las condiciones anteriores.

Al marcar **Registrar una inspección en este movimiento**, se exige la persona activa que realmente la hizo y las condiciones física/operativa observadas para entrega y/o recepción correspondientes. El responsable puede seleccionarse como inspector si realmente inspeccionó; no se preselecciona ni se toma del usuario Identity. En transferencia con inspección quedan registrados recepción y nueva entrega, sin sustituir lo observado anteriormente. La conciliación sigue sin inventar una inspección o fecha antigua.

La fotografía principal obligatoria para **finalizar nuevas altas** permanece intacta. No se añadió una foto obligatoria por cada asignación ni se cambió Cloudinary/Data Protection.

## Operación atómica, permisos y concurrencia

`AssignmentService.ExecuteWithClassificationAsync(command, classification)` usa un solo contexto y transacción, lock FOR UPDATE del activo, revisión operativa y custodia esperada. La solicitud incluye empresa/uso/área junto al comando de custodia y se audita con valores antes/después. Una confirmación conjunta incrementa una revisión, abre/cierra la custodia y agrega una operación de auditoría; no encadena dos servicios que confirmen transacciones separadas.

Si falla una validación o el INSERT de auditoría después de enviar UPDATE/INSERT, rollback restaura clasificación, revisión y custodia. Los catálogos creados explícitamente antes permanecen. Reintentar la misma solicitud devuelve el recibo; reutilizarla con otro contenido no duplica ni sobrescribe hechos. El índice único parcial sigue impidiendo dos custodias activas.

La operación independiente `ClassifyAsync` conserva su uso para cambiar solo empresas/área. Transferir y devolver conservan periodos y auditoría; devolver no renumera el código ni cambia las empresas. Únicamente Libre/Ocupado, derivados de existencia de custodia, sin tercer estado ni selector manual.

Administrador y Sistemas mantienen escritura; Consulta solo lectura. Actor, cuenta activa/sello/roles se resuelven en servidor. No se crea otra cuenta o permiso al crear un trabajador. La advertencia de nombres revisa metadatos ligeros con comparación Unicode consistente; las restricciones únicas del catálogo/código y los IDs siguen siendo autoridad de persistencia.

## Migración — preparación local histórica, aplicada posteriormente el 03/12

**`20261201210110_ContextualAssignments`**, posterior a SimplifiedInventoryExperience, con SQL idempotente `Infrastructure/Persistence/Migrations/ContextualAssignments.review.sql`.

- Relaja NOT NULL de `areas.DepartmentId`, `equipment_custodies.WorkerAreaId`, `WorkerAreaName` y `WorkerDepartmentName` para hechos nuevos incompletos.
- Mantiene todas las FKs restrictivas y relaciones previas; no cambia valores existentes, códigos, activos, fotos o auditoría.
- Agrega índice único filtrado de nombre de área cuando DepartmentId es nulo, conservando el índice previo por departamento/nombre.
- No crea departamentos/áreas/personas genéricos ni tablas nuevas; no actualiza historia.
- Down comprueba primero que nadie use organización opcional; se detiene si encuentra nulos, en lugar de inventar GUID vacíos o texto de sustitución.

SHA-256 del archivo SQL revisado: `0E393C1C07DAD29CB3C695BC8D7F9FAF04C0C0218D8798EA642D7F5521D9348D`.

SQL comparado con EF y ejecutado dos veces en una base desechable antes de la aplicación autorizada descrita arriba. No se reescribieron migraciones aplicadas ni los contextos Identity/DP. Otro destino necesita autorización/comprobación propias; la rama indicada ya está actualizada.

## Resultados automatizados locales históricos

Suite Release local: **112 aprobadas /0 fallidas /10 remotas omitidas de122**, con cuatro opt-ins PostgreSQL loopback. Ocho tests nuevos en `ContextualAssignmentTests`:

- Persona sin organización, área sin departamento y asignación conjunta sin inspección.
- Organización completada y nombres actualizados después, sin reescribir snapshots.
- Fallo real de trigger de auditoría, rollback completo y reintento idempotente.
- Asignaciones conjuntas concurrentes con un solo ganador y clasificación coincidente con su custodio.
- Empresas distintas, transferencia inválida sin cambios parciales y transferencia/devolución válidas.
- Inspección explícita completa, persona independiente de Identity/custodio.
- Aviso de homónimos, confirmación, permisos de escritura rechazados para no autorizados.
- Upgrade con relaciones anteriores, script repetible, organización opcional sin seeds y Down bloqueado cuando se utiliza.

La regresión anterior de migración de códigos ahora aplica las migraciones posteriores antes de consultar con el modelo actual; no se eludió la comprobación del SQL anterior. No se habilitaron opt-ins Neon ni se generaron fixtures remotos nuevos en esta implementación.

## Recorridos reales locales en navegador

Chrome visible, HTTPS7481, PostgreSQL17 loopback e Identity de pruebas. Activos de preparación creados mediante Registro rápido, imagen sintética procesada/confirmada en almacenamiento de prueba y finalización, respetando la foto obligatoria. Las operaciones de asignación/catálogos se realizaron por UI, no por INSERT de fixtures.

En escritorio1440×900 y móvil390×844 se probaron:

1. Alta contextual de empresa y responsable sin organización; selección automática, confirmación conjunta y Ocupado.
2. Edición contextual de persona y creación de área sin departamento, conservando empresa/usuaria/responsable elegidos.
3. Misma empresa por defecto y empresas distintas explícitas; apertura de una clasificación existente distinta sin sobrescribirla.
4. Transferencia y devolución sin inspección, historial y empresas conservados; asignación a persona existente.
5. Fallo de auditoría controlado **solo en el harness local**, desde la confirmación de UI: se comparó el activo/relaciones/custodia antes/después, sin ninguna modificación; el formulario retuvo valores y su reintento abrió una sola custodia.
6. Inspección marcada sin inspector: error junto al selector y ningún cambio parcial. Crear inspector contextual solo por nombre, sin organización/habilitación de recepción; completar observaciones y confirmar.
7. Posible homónimo: Usar existente sin crear otra persona; departamento creado y editado desde el área usando un único diálogo y conservando el nombre del área.
8. Cambiar solo usuaria mediante clasificación independiente, sin crear otra custodia; sistemas autorizado y consulta sin controles de escritura habilitados.

**72 comprobaciones estado/viewport**:30por cada recorrido+12suplementarias, en360×800,390×844,768×1024,1024×768,1440×900y1920×1080. Axe0/overflow horizontal0/errores de página0. No certifican Safari, cámara física, latencia remota o un teléfono físico. Las primeras esperas del guion de preparación de fotografías se retomaron sobre el mismo ID; no se cuentan como recorridos adicionales ni errores nuevos de Asignaciones.

Impeccable: contexto/craft-floor, inspección visual y revisor fresco. Se corrigieron los P2 de error global fuera de vista y nombres seleccionados cortados: aviso dentro del pie con foco, y nombres completos debajo de los selectores. Revisor delta: **ship, ambos resueltos**. También se corrigió el cierre temprano del editor de catálogo: ahora espera a actualizar/seleccionar en el formulario principal antes de cerrar, para mantener foco y evitar una segunda apertura durante la recarga.

## Comparación equivalente, sin errores deliberados

Se ejecutó el mismo objetivo desde un activo definitivo ya seleccionado: **empresa nueva + persona nueva sin estructura organizativa previa → asignación confirmada**. Baseline83a21d7 en copia local HTTPS7483, código nuevo en7481; ambas bases aisladas y mismo patrón de Identity/foto. Autenticación, preparación del activo, Axe y capturas quedaron fuera de la medición temporal. El recorrido anterior sigue explícitamente Nueva entrada en el catálogo; no se afirma que sea la secuencia mínima posible de un experto.

| Medida | Antes | Después |
|---|---:|---:|
| Clics |14|5|
| Campos de texto completados |6|2|
| Selecciones de listas |10|0|
| Cambios a otra vista del módulo |2|0|
| Selecciones/cambios de catálogo |4|0|
| Revisiones del activo consumidas |2|1|
| Recorrido de scroll de ventana, escritorio |1882px|857px|
| Recorrido de scroll de ventana, móvil |4875px|1087px|
| Ejecución guiada local, escritorio |6,816s|3,728s|
| Ejecución guiada local, móvil |7,754s|3,776s|

Los dos campos nuevos son nombre de empresa y nombre completo. Se eliminan del trabajo obligatorio departamento, área y condiciones/inspector de una inspección no solicitada. Los tiempos son **ejecución automatizada de acciones reales en UI con esperas de persistencia**, sin tiempo humano de escribir/decidir; no son una promesa de que una persona completa la entrega en cuatro segundos ni un benchmark de Render/Neon. El scroll suma movimientos programáticos de la ventana, no gestos físicos medidos. La reducción de cambios de contexto y campos es la conclusión reproducible.

## Evidencias y cierre de la fase local histórica

Capturas reales ignoradas en `.impeccable/review/`:

- `assign-context-mobile-ready-no-organization-390x844.png`.
- `assign-context-desktop-assigned-1440x900.png`.
- `assign-context-mobile-transfer-different-companies-390x844.png`.
- `assign-context-mobile-atomic-failure-retains-input-390x844.png`.
- `assign-context-department-context-one-dialog-390x844.png`.
- `assign-context-inspection-inline-error-1440x900.png`.
- `assign-compare-before-mobile.png`, `assign-compare-after-mobile.png`.

Directorio externo `C:\Users\jose1\AppData\Local\Temp\opencode\contextual-assignments-20261201`: TRX, `desktop.result.json`, `mobile.result.json`, `supplement.result.json`, cuatro `compare-*.json`, estado y guiones del harness local. La copia anterior está en `contextual-assignments-before-20261201`. Las capturas de revisión remota previas en `ASSIGNMENT_USABILITY_REVIEW_20261201.md` documentan el diagnóstico, no la validación de este código nuevo.

Código/migración/Markdown quedan **sin commit, push ni despliegue**. No se conectó a Neon, production o Cloudinary durante esta implementación, ni se cambiaron credenciales/configuración Render/Data Protection. No se eliminaron fixtures ni fotografías remotos. Las bases aleatorias de pruebas/harness son locales desechables; no representan datos empresariales.

Cierre verificado: Build Release **0errores/0advertencias**, Publish Release193archivos con Blazor/`form-ux.js`/SkiaLinux y sin certificados privados/secrets/.env/configuración Development. EF sin diferencias posteriores al snapshot preparado. Escaneo254archivos de texto comparados con8secretos locales:0coincidencias reales, sin imprimir valores. `git diff --check` correcto; DataProtection, Cloudinary y migraciónSimplifiedInventoryExperience ya aplicada sin diferencias. Detector Impeccable final `[]`; el aviso tipográfico del editor contextual se alineó a1,3rem de la escala existente.

Se detuvieron los hosts locales7481/7483 y PostgreSQL55441; se comprobaron0bases inventariocpr_* restantes en el cluster local. TRX/JSON/capturas se conservaron. La limpieza automática se limitó a bases desechables creadas por los tests y el harness, no a registros ni imágenes remotos de ninguna validación anterior.
