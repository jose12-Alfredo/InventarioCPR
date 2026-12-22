# Módulo de Mantenimiento — 18/12/2026

Estado: **estructura actualizada en Neon de pruebas** el 21/12/2026 con `3a8d087`, tras el ensayo local. Sin publicación. Las secciones anteriores a §16 describen el estado en cada etapa.

## 1. Qué hace

Entrada en el menú lateral: **Mantenimiento** (`/mantenimiento`). Cinco vistas:

| Vista | Ruta | Contenido |
|---|---|---|
| Resumen | `/mantenimiento` | 9 indicadores del mes (programados, pendientes, en proceso, completados, vencidos, sin planificación, % de cumplimiento, gasto del mes, gasto acumulado del año). Cada indicador abre la lista filtrada. Gráficos: distribución anual, cumplimiento mensual, gastos mensuales, cumplimiento por empresa propietaria, mantenimientos por tipo. Cada gráfico tiene «Ver datos en tabla». |
| Planificación mensual | `?vista=mensual` | Selector de mes y año (diciembre → enero cambia de año), indicadores del mes, tres listas: «Programados del mes», «Vencidos de meses anteriores», «Sin planificación». Búsqueda, filtros combinables (propietaria, usuaria, categoría/subcategoría, área, responsable, tipo, estado), orden por columna, paginación, columnas elegibles (se recuerdan en el navegador), selección múltiple y programación de seleccionados, menú ⋮ por fila (Iniciar, Registrar realizado, Reprogramar, Cancelar), exportación. |
| Planificación anual | `?vista=anual` | 12 meses con programados, completados, pendientes, vencidos, % y gasto. Un clic abre el mes. «Programación masiva» por empresa, categoría/subcategoría y área, con vista previa (qué se crea y qué se omite y por qué) antes de confirmar. |
| Historial | `?vista=historial` | Mantenimientos con rango de fechas, filtros, orden y paginación; datos del activo **tal como eran en esa ejecución** (empresa, área, responsable). |
| Configuración | `?vista=configuracion` | Frecuencias reutilizables, frecuencia por categoría/subcategoría (con herencia de la principal) y listas de verificación por categoría. |

Además:

- **Registro / detalle** (`/mantenimiento/registrar`, `/mantenimiento/{id}`): trabajo, lista de verificación, condición final, gastos, evidencias e historial de cambios.
- **Expediente del activo** (Inventario → ver expediente → pestaña «Mantenimiento»): último y próximo preventivo, completados, gasto acumulado, frecuencia, historial reciente, repuestos y fotos.
- **Reportes** (botón «Reportes»): mensual, anual, cumplimiento, vencidos, sin planificación, historial y gastos por activo, empresa y categoría. CSV con `;` (abre directo en Excel en configuración regional hispana), respetando los filtros activos; las celdas que empiezan con `=`, `+`, `-`, `@` se neutralizan.

## 2. Decisiones del usuario (18/12) y cómo se aplicaron

| Decisión | Implementación |
|---|---|
| **Condición final (opción A).** Siempre se guarda en el mantenimiento; casilla para actualizar la condición del activo, marcada solo con inspección física y operativa completas; inspección vinculada en la misma transacción; nunca sobrescribir una inspección más reciente; no tocar disponibilidad ni asignaciones. | `MaintenanceRecord.FinalPhysicalCondition/FinalOperationalCondition` siempre. Si la casilla está marcada se crea una `EquipmentInspection` (la entidad existente) con `MaintenanceRecord.InspectionId`, dentro de la transacción de cierre. Si existe una inspección con fecha posterior a la finalización, la casilla se deshabilita y el servidor rechaza la actualización. Custodias y disponibilidad no se modifican (prueba `ConditionUpdateCreatesALinkedInspection…`). La inspección necesita técnico responsable: es quien la firma. |
| **Documentos:** fotos y PDF, máx. 10 MB, almacenamiento existente con acceso controlado; local con almacenamiento falso. | JPEG/PNG reprocesados con el pipeline de fotos existente; PDF solo si es un PDF «plano» (sin JavaScript, acciones automáticas ni archivos incrustados). Contenido servido por `/api/maintenance/{id}/attachments/{id}/content` con autorización, `Cache-Control: private, no-store`. Duplicado por hash + idempotencia por solicitud; nunca se sobrescribe. En producción usa Cloudinary autenticado; en Development, `Maintenance:LocalFileStorage`. |
| **Correcciones (opción B):** Administrador y Sistemas; motivo, usuario, fecha y hora, valores anteriores y nuevos, campos; registro original conservado; historial consultable; sin borrado físico; relaciones actualizadas en una transacción; permisos en el servidor. | «Corregir» en un completado. Cada corrección es un evento con actor Identity, hora, motivo y la lista campo → antes → después. Si cambia la fecha de finalización o la condición, se corrige también la inspección vinculada (salvo que haya una más reciente) y la fecha del próximo preventivo generado si aún está pendiente. Gastos agregados o anulados después del cierre exigen motivo y quedan como corrección. No hay operación de borrado. |
| **Elegibilidad (opción A):** solo definitivos, libres u ocupados; borradores excluidos; regla centralizada y preparada para bajas. | `MaintenanceEligibility` es el único lugar que decide. Hoy: definitivo = elegible, borrador = no. Cuando exista el módulo de bajas, ese mismo método debe rechazar activos dados de baja; los pendientes y el historial se conservan. No se crearon estados nuevos. |

## 3. Reglas de negocio implementadas

- **Tipos:** Preventivo, Correctivo, Predictivo, Inspección. **Estados guardados:** Pendiente, En proceso, Completado, Cancelado. **Vencido** no se guarda: es «Pendiente con fecha programada anterior a hoy» (hora de Bolivia, UTC−4). Un trabajo **en proceso** pasada su fecha muestra «fuera de fecha» como advertencia; los correctivos no, porque su fecha es la del reporte.
- **Frecuencias:** mensual, bimestral, trimestral, cuatrimestral, semestral, anual, personalizada (meses o días) y «sin mantenimiento periódico». Se definen por categoría o subcategoría (la subcategoría hereda de la principal si no tiene propia) y el activo puede tener la suya. Base: fecha programada o fecha de ejecución. Meses conservan el día o usan el último día del mes (31/01 + 1 mes = 28 o 29/02).
- **Siguiente preventivo:** al completar un preventivo se genera el siguiente una sola vez (idempotente) según la frecuencia efectiva. Nunca se inventan fechas anteriores: un activo sin historial queda en «Sin planificación» hasta que alguien lo programe.
- **Sin duplicados:** un activo no puede tener dos preventivos abiertos; la programación individual y masiva rechaza u omite el mismo tipo en la misma fecha. Bloqueo por activo en PostgreSQL; dos solicitudes simultáneas nunca crean dos.
- **Correctivos:** se registran libremente; solo mueven el preventivo pendiente si el usuario marca «Este trabajo cumple el preventivo del activo».
- **Reprogramar:** exige motivo (≥ 5 caracteres) y conserva la fecha original; queda en el historial.
- **Iniciar:** la fecha no puede ser futura; la condición actual del activo se copia como condición inicial.
- **Completar:** fecha de finalización obligatoria; trabajo realizado obligatorio; diagnóstico obligatorio en correctivos; condición operativa final obligatoria.
- **Cancelar:** exige motivo; el registro se conserva y no cuenta para el cumplimiento.
- **Cumplimiento del mes** = completados ÷ (programados del mes − cancelados), con fecha programada vigente.
- **Gastos:** varias líneas por mantenimiento (repuesto, mano de obra, servicio externo, transporte, otro), cantidad y precio decimales exactos (`numeric`), redondeo AwayFromZero a 2 decimales, bolivianos. No se editan: se anulan con motivo y se conservan tachados. Un mantenimiento puede no tener gastos.
- **Lista de verificación:** al crear el mantenimiento se **copia** la plantilla de la categoría; editar la plantilla después no cambia mantenimientos existentes. Los correctivos empiezan sin actividades: se agregan las que se hicieron.
- **Contexto histórico:** ver la sección 10. Se guarda al iniciar el trabajo, con las asignaciones de su fecha real de inicio, y no cambia después.
- **Concurrencia e idempotencia:** cada escritura lleva un identificador de solicitud y la revisión esperada; repetir una solicitud no duplica, y un cambio simultáneo se informa como conflicto.

## 4. Permisos

| Rol | Puede |
|---|---|
| Administrador, Sistemas | Todo: programar, iniciar, registrar, corregir, gastos, evidencias, configuración. |
| Consulta | Ver resumen, planificación, historial, detalle, reportes y evidencias. La página de registro muestra un aviso en vez del formulario. |

Las comprobaciones están en los servicios (`IInventoryAccess`), no solo en la interfaz. Escrituras bloqueadas también si el entorno no permite escritura (`Inventory:ProductionWritesEnabled`). Sin restricción por empresa (no existe en el sistema).

## 5. Arquitectura

- **Modelo** (`Infrastructure/Persistence/Models/Maintenance.cs`, mapeo `MaintenanceMapping.cs`): `MaintenanceFrequency`, `MaintenancePolicy` (categoría o activo), `MaintenanceTemplate` + `MaintenanceTemplateItem`, `MaintenanceRecord`, `MaintenanceActivity`, `MaintenanceCost`, `MaintenanceAttachment`. Reutiliza `Equipment`, `EquipmentCategory`, `EquipmentInspection`, empresas, personas, áreas y el historial de auditoría existente (no se duplicaron entidades).
- **Migración** `20261218162649_MaintenanceModule`: solo agrega 8 tablas (`maintenance_*`), índices (incluido el único parcial «un preventivo abierto por activo») y restricciones de importes y fechas; no modifica tablas existentes. SQL revisado en `Infrastructure/Persistence/Migrations/MaintenanceModule.review.sql`; una prueba compara el script con la migración. La cuenta limitada `inventariocpr_app` recibe INSERT/UPDATE sobre las tablas nuevas con la rutina existente de `InventarioCPR.Operations`; el módulo **nunca borra filas**, así que no requiere permiso DELETE.
- **Aplicación** (`Application/Maintenance/`): `MaintenanceSchedule` (fechas, cumplimiento, dinero — puro y probado), `MaintenanceRules` (elegibilidad y resolución de frecuencias), `MaintenanceService` (escrituras), `MaintenanceQueries` (lecturas paginadas en PostgreSQL), `MaintenanceConfigurationService`, `MaintenanceAttachmentService`, `MaintenanceReports`.
- **Infraestructura** (`Infrastructure/Maintenance/`): almacenamiento de archivos (Cloudinary autenticado / carpeta local) y endpoints de evidencias (subida con antiforgery, contenido con autorización).
- **Interfaz** (`Components/Maintenance/`, `Components/Pages/Maintenance.razor`, `MaintenanceRecord.razor`, `wwwroot/css/maintenance.css`, `wwwroot/js/maintenance.js`): reutiliza el sistema de diseño C&P (`ds-*`); estilos propios solo con prefijo `mnt-`.
- **Archivos compartidos tocados (mínimo):** `NavMenu.razor` (entrada del menú, reemplaza «Próximamente»), `MainLayout.razor` (ruta de navegación), `App.razor` (hoja de estilos), `TechnicalFormPreview.razor` (pestaña del expediente), `LucideIcons.cs` (13 iconos), `InventoryDbContext.cs`, `Program.cs`, dos pruebas que listan migraciones pendientes.

## 6. Verificación realizada (local, datos ficticios)

**Compilación:** Release 0 errores, 0 advertencias.

**Pruebas automatizadas:** suite completa Release con las cuatro bases locales habilitadas: **241 aprobadas, 0 fallidas, 10 omitidas** (las 10 omitidas requieren Neon y no se activaron a propósito). `MaintenanceTests.cs` aporta 26 pruebas: fechas y frecuencias, cambio de año, Bolivia a medianoche, transiciones, dinero, CSV, PDF seguro, duplicados y concurrencia, programación masiva, reprogramación, siguiente preventivo, correctivos, inspección vinculada, correcciones, gastos, contexto histórico, listas, roles de solo lectura, evidencias, reportes y script revisado.

**Anfitrión de verificación** (fuera del repositorio, en la carpeta temporal de la sesión): la aplicación real con Identity, base local nueva y datos ficticios creados mediante los servicios reales (3 empresas ficticias, 6 personas, 7 categorías, 36 activos definitivos con foto y 2 borradores, un año de mantenimientos encadenados, correctivos y gastos). Nombres extremos incluidos (empresa y nombre de activo muy largos, palabra de 60 caracteres sin espacios).

**Matriz de navegador:** Chromium 156 y WebKit 27.2 (Playwright) × 9 anchos (1920, 1440, 1280, 1024, 768, 430, 390, 360, 320; incluye 1920×1080, 1440×900, 1024×768, 768×1024, 390×844 y 360×800) × 10 pantallas (resumen, mensual, vencidos, anual, historial, configuración, registrar, pendiente, completado, en proceso) = **180 comprobaciones, 180 limpias**: sin desplazamiento horizontal de página, sin elementos fuera del viewport, sin texto que desborde su caja, sin solapamientos entre botones/enlaces/etiquetas/títulos y **0 violaciones Axe** (WCAG 2.0/2.1 A y AA). Además se revisaron las capturas a mano, porque la medición no detecta todo (ver §7).

**Recorridos reales como usuario** (Chromium 1440×900 y WebKit 390×844, cuenta Administrador salvo indicación):

1. Programación masiva desde la vista anual con vista previa: 36 creados, 2 borradores omitidos con su motivo. Repetida: «Nada que programar», cada activo con «Ya existe MNT-… del mismo tipo y fecha».
2. Menú ⋮ de fila → Iniciar → «En proceso».
3. Reprogramar: sin motivo se detiene; con motivo muestra «reprogramado · antes dd/mm/aaaa».
4. Registrar un correctivo ya terminado (búsqueda de activo, diagnóstico, trabajo, condiciones): sin técnico se detiene con el error junto al campo; con técnico queda «Completado», la casilla de condición venía marcada y el expediente muestra la nueva condición.
5. Gastos después del cierre: dos líneas (350,50 y 2 × 75), anulación de la segunda con motivo; total Bs 350,50; cada cambio aparece como «Corrección» con su motivo.
6. Evidencias: un «PDF» falso no permite adjuntar; PNG y PDF reales se adjuntan, se ven agrupados por etapa y el contenido se sirve con `private, no-store`.
7. Corrección del completado: sin motivo no guarda; con motivo guarda y el historial lista campo, valor anterior y nuevo.
8. Expediente del activo, pestaña Mantenimiento: último/próximo preventivo, completados, gasto acumulado e historial reciente.
9. Exportar historial filtrado por código: CSV con solo las filas del filtro.
10. Roles: Consulta no ve «Registrar», menús ⋮, «Corregir» ni «Agregar gasto», y la página de registro muestra el aviso. Sistemas ve todo.

Capturas (no se suben al repositorio): `InventarioCPR/.impeccable/review/maintenance-*.png` — 48 de la matriz (8 pantallas × 1440/768/390 × Chromium/WebKit) y 31 de los recorridos.

**Impeccable:** cargado antes de diseñar; detector sin anti‑patrones; 4 avisos (tamaño de 11 px y radio de 4 px fuera de la escala) corregidos con tokens del sistema.

## 7. Problemas encontrados y soluciones

| Problema | Solución |
|---|---|
| Pestañas de la lista mostraban `@Count(...)` literal (Razor lo tomaba por un correo). | `@(Count(...))`. |
| Tabla mensual 48 px más ancha que la página a 1440 y estados partidos letra por letra («Co mp let ad o»). | Celdas con `overflow-wrap: break-word` (solo el nombre del activo corta palabras sin espacios), estados y fechas sin cortes, y un nivel intermedio: entre 62 y 90 rem categoría, usuaria, área, tipo y último mantenimiento pasan bajo el nombre. |
| Las 5 pestañas del módulo y las de configuración quedaban fuera de la pantalla entre 768 y 1024 px (zona desplazable sin foco según Axe). | Nombres cortos según el ancho del contenido (container query), y las pestañas internas pasan a otra línea. |
| Selector de categoría del filtro desplazable y sin foco a 768–1024 px. | Filtros en dos columnas hasta 56 rem. |
| Gastos ensanchaban la tarjeta en celular. | Cada gasto en dos líneas bajo 30 rem. |
| Un error bajo un campo estiraba los campos vecinos de la fila. | `align-items: start` en la grilla del formulario. |
| Etiquetas de meses partidas en celular («Ma r», «Ag o») y eje con «24,50» en conteos. | Inicial del mes en gráficos estrechos (nombre completo en la etiqueta accesible, al tocar y en la tabla) y escala redondeada a 2, 5 o 10 × potencia de diez. |
| Bloque gris en la última fila incompleta de indicadores. | Separadores de 1 px por celda en vez de fondo gris. |
| Correctivos en proceso marcados «fuera de fecha» por la fecha del reporte. | La advertencia aplica solo a trabajo planificado. |
| Consulta veía un formulario de registro deshabilitado. | Aviso claro con enlace al historial. |
| Ruta superior mostraba solo «Inicio». | Sección «Mantenimiento» agregada. |

## 8. Límites y riesgos (honestos)

- **WebKit de Playwright en Windows no implementa `input type="date"`** (lo convierte en texto). Por eso los campos de fecha no pudieron ejercitarse en WebKit; en Chromium sí. Safari de macOS/iOS sí implementa fechas, pero **no se probó en Safari real ni en un iPhone físico**. WebKit 26 no está instalado en esta máquina.
- **Cámara física no probada:** «Tomar foto» usa `capture="environment"`; se probó con archivos.
- **Cloudinary real:** probado el 21/12/2026 con archivos ficticios (sección 14). Encontró y corrigió dos fallos que impedían usar PDF.
- **Reportes solo en CSV.** No hay PDF ni Excel nativo.
- **Evidencias sin visor con zoom propio:** la miniatura abre el archivo en una pestaña nueva (zoom del navegador).
- **Módulo de bajas:** aún no existe; `MaintenanceEligibility` es el punto donde agregarlo.
- **Fotos de activos en el anfitrión:** se guardaron en memoria; tras reiniciar el anfitrión las miniaturas de Inventario devolvían 503. Es un límite del anfitrión de prueba, no del módulo.
- La migración **no se aplicó en Neon** ni en ninguna base remota. Antes de publicarla: respaldo, validación en la base de pruebas con autorización y la rutina de `PRODUCTION_SETUP.md` §8.

## 9. Ejecutar en local

1. PostgreSQL local y la conexión de desarrollo de siempre (User Secrets), con la base marcada `Pruebas`.
2. Aplicar la migración en esa base local: `dotnet ef database update --context InventoryDbContext` (o la rutina de `InventarioCPR.Operations`).
3. Evidencias sin Cloudinary: en Development, `dotnet user-secrets set "Maintenance:LocalFileStorage" "C:\ruta\temporal\mantenimiento"`.
4. `dotnet run` y abrir **Mantenimiento** en el menú. Configurar primero frecuencias y listas en «Configuración».
5. Pruebas: `dotnet test InventarioCPR.Tests -c Release`; las de PostgreSQL se habilitan con las variables locales habituales (`INVENTARIOCPR_*_LOCAL_POSTGRES`) apuntando a un servidor loopback.

## 10. Ajustes de la revisión del 18/12/2026 (antes del commit)

El usuario autorizó corregir los puntos 1, 2 y 3 de la auditoría de fechas y pidió siete ajustes. Todo es local; sin commit, push, Render ni Neon.

**1. Programación individual.** Botón «Programar mantenimiento» en la cabecera de Mantenimiento (con buscador de activos), «Programar otro mantenimiento» en el menú ⋮ de cada fila y «Programar mantenimiento» en la pestaña Mantenimiento del expediente. Se elige activo, tipo, fecha, técnico, proveedor y motivo. Antes de confirmar, la ventana lista los mantenimientos abiertos del activo y comprueba en el servidor (`MaintenanceService.CheckScheduleAsync`):
- **Bloquea** solo el duplicado real: mismo tipo y misma fecha, o un segundo preventivo abierto (partiría el ciclo). También fechas anteriores a 2000 o a más de 5 años.
- **Advierte** sin bloquear: fecha pasada, trabajos en proceso y trabajos abiertos a ±7 días («Puede programarlo igual si son trabajos distintos»).
- El plan preventivo no se mueve ni se reemplaza. Tipos distintos pueden estar abiertos a la vez.

**2. Integridad del historial.** Al iniciar el trabajo (o al registrarlo ya hecho) se guarda una copia del contexto **en la fecha real de inicio**, calculada por `MaintenanceContextResolver`:
- Responsable y área: la custodia vigente al cierre de ese día (hora de Bolivia); el área es la registrada en la entrega. Si la asignación cambió ese día, se toma la vigente al cierre y se anota.
- Empresas propietaria y usuaria: la última clasificación auditada anterior al cierre del día; si solo hay cambios posteriores, el valor «anterior» del primero. La empresa propietaria es evidencia del sistema, no una suposición.
- Si no hay registros de ese día (antes de que el activo se registrara o de la conciliación de custodias), la parte queda como **«Sin información histórica»**, distinta de **«Libre · sin responsable»**. Nunca se copian los datos actuales.
- Columnas nuevas en `maintenance_records`: `ContextSource` (Records, Insufficient, Manual, Current), `ContextDate`, `ContextNote`, `ContextCompaniesKnown`, `ContextCustodyKnown`, con una restricción: un contexto manual exige justificación y uno iniciado nunca es «Current». Se agregaron a la migración del módulo, que **no está publicada**.
- **Completar o corregir el contexto** (Administrador y Sistemas, comprobado en el servidor): responsable o libre, empresas y área, con justificación obligatoria (≥ 10 caracteres). Queda en el historial como «Contexto completado manualmente» con valores anteriores y nuevos.
- Corregir la fecha de inicio recalcula el contexto y registra cada cambio; un contexto completado a mano no se recalcula.
- **Registros tardíos y plan:** ver RN-144. Un preventivo cumplido posterior deja el plan como está; un preventivo abierto conserva su fecha si la calculada ya pasó; la condición inicial es la de la fecha de inicio; la condición final nunca reemplaza una inspección más reciente. Un preventivo registrado como ya terminado se guarda completado de una vez y no compite con el preventivo abierto.

**3. Última modificación.** Tarjeta «Fechas»: «Registrado» (fecha, hora y usuario) y «Última modificación» (fecha, hora y usuario; también cuenta gastos y evidencias). Columnas `UpdatedById` y `UpdatedByName`. El historial completo sigue debajo.

**4. Formato de fechas.** Todas las fechas usan `MaintenanceSchedule.Format` (DD/MM/AAAA con barra fija y cultura invariante) en pantallas, historial, mensajes y CSV. Se mantiene el selector nativo; junto a cada uno (registrar, completar, programar, reprogramar, masiva, filtros del historial) una línea muestra la fecha elegida escrita: «martes 15 de junio de 2027 · 15/06/2027». Sin dependencias nuevas.

**5. Zona horaria.** `MaintenanceSchedule.LocalDate`, `DayBounds` y `FormatInstant` convierten siempre a Bolivia (UTC−4). Se corrigió un mensaje que mostraba en UTC la fecha de una inspección posterior.

**6. Correctivos.** Empiezan sin actividades; no copian la lista preventiva de la categoría. Preventivos, predictivos e inspecciones la siguen copiando.

### Verificación de esta revisión

- **Pruebas automáticas:** 248 aprobadas, 0 fallidas, 10 omitidas (las que exigen Neon y no se ejecutan) de 258, con PostgreSQL local. Se repitieron **en modo servidor UTC** (`INVENTARIOCPR_TEST_SERVER_TZ=UTC`, en `InventarioCPR.Tests/ServerTimeZoneSimulation.cs`): zona local UTC y cultura invariante en todo el proceso, igual que el contenedor de Render, también con 248/0/10. Una prueba confirma que la simulación está activa (incluido `DateTime.Now`, que en Windows usa una caché propia).
- **Pruebas nuevas (6):**
  - programación individual (tipos adicionales, duplicados, advertencias, plan intacto);
  - activo con tres custodias, dos clasificaciones, cambio el mismo día, libre, sin información, contexto de hoy, historial «Sin información histórica», completado manual con permisos y auditoría, corrección de fecha y cambios posteriores que no alteran lo guardado;
  - registros tardíos (plan, condición inicial, inspección más reciente, preventivo pasado con uno abierto);
  - correctivos sin lista y registro/última modificación;
  - medianoche en Bolivia (23:30 del 18/12 = 03:30 UTC del 19/12): hoy, futuro rechazado, vencido una hora después, reprogramar, mes y CSV sin corrimiento;
  - fechas puras: 03:59Z frente a 04:00Z, fin de año, `DayBounds`, formato con cinco culturas y nombre del día.
- **Navegador**, anfitrión local en **modo servidor UTC** (proceso en UTC, cultura invariante, sesión PostgreSQL en UTC), base local nueva con datos ficticios, incluido un activo con tres asignaciones históricas y otro sin historia. Chromium a 1440×900 y 390×844:
  - programar desde la cabecera, una fila y el expediente;
  - advertencia del mismo día, duplicado y segundo preventivo bloqueados;
  - cuatro registros pasados (Ana, Luis, libre, sin información) con el contexto correcto;
  - completado manual (sin justificación se rechaza) y su historial;
  - correctivo sin actividades, registro y última modificación con hora de Bolivia, historial con «Sin información histórica».
- **Matriz de regresión:** 11 pantallas × 9 tamaños (320 a 1920) en Chromium y WebKit: **99/99 limpias en cada motor**, sin overflow, recortes ni solapamientos por elemento y sin violaciones Axe. En WebKit, 6 tamaños registraron en la consola «Fetch API cannot load …/_session due to access control checks» al navegar rápido entre páginas: es la comprobación de sesión compartida de `app-start.js` cancelada por la navegación, no se tocó en este módulo y no afectó a las páginas.
- **Capturas:** `.impeccable/review/maintenance-review-*` (ignoradas por git).

### Límites de esta revisión

- **Registrar dos veces el mismo trabajo pasado:** resuelto el 21/12, ver §11.
- **Ubicación histórica:** se usa la última ubicación observada antes de la fecha; si no hay, «Sin registro». La sede compartida actual no se usa como histórica.
- **Área histórica de un activo libre:** se muestra solo si la clasificación auditada la registraba; si no, «Sin área».
- **Activos registrados antes de la auditoría de clasificaciones:** sus mantenimientos anteriores quedan como «Información insuficiente» hasta completarlos a mano. No se inventa nada.
- **Simulación UTC:** se hizo en Windows reemplazando la zona del proceso; no es un contenedor Linux real ni Render.
- **WebKit de Playwright en Windows** sigue sin selector de fecha: las líneas de fecha escrita y los recorridos con fechas se probaron en Chromium. No se probó Safari real ni un iPhone físico.

## 11. Última revisión funcional, 21/12/2026 (antes de autorizar commit y push)

Todo en local, con datos ficticios. Sin commit, push, Render ni Neon.

**1. Preventivos proyectados del año.** Antes de esta revisión la vista anual **no** los mostraba: solo contaba registros reales. Ahora:
- La planificación anual tiene un calendario por activo × 12 meses. Un trimestral de enero muestra también abril, julio y octubre.
- Cada tarjeta de mes indica «N proyectados»; la planificación mensual tiene la pestaña «Proyectados»; hay un reporte CSV «Preventivos proyectados del año».
- Se distinguen con icono, texto y borde: Completado, Programado (pendiente), En proceso, Vencido y **Proyectado** (borde punteado, círculo punteado).
- Son un cálculo de solo lectura (`MaintenanceSchedule.Project`), encadenado desde el preventivo abierto con la frecuencia y la base vigentes. **No se guardan**: no crean órdenes, gastos ni vencimientos, y no entran en programados, pendientes ni cumplimiento. Al completar un preventivo, el siguiente real ocupa el lugar de la primera proyección.
- Un activo con frecuencia pero sin preventivo programado no se proyecta, porque no hay fecha de partida: se avisa cuántos son y se enlaza a «Sin planificación».
- Con base «fecha de ejecución», un preventivo vencido se proyecta suponiendo que se realiza hoy; la fecha real se ajusta al completarlo.

**2. Trabajo repetido.** Al elegir activo, tipo y fecha, si ya hay un mantenimiento **completado** del mismo tipo que empezó o terminó ese día, aparece un aviso con enlace a cada uno (se abre en otra pestaña, sin perder lo escrito). El servidor no guarda hasta marcar «Es un trabajo adicional distinto; registrarlo igualmente», también con dos personas a la vez. La confirmación queda en el historial como «Trabajo adicional confirmado».

**3. Migración y reversión.** Probada sobre copias de tres bases locales ficticias (483, 208 y 516 filas; una desde la versión del 10/12); las originales no cambiaron.
- Aplicar: 46 tablas anteriores iguales fila por fila, 675 elementos de estructura intactos, 8 tablas nuevas y 6 frecuencias. El script revisado da el mismo resultado, se puede ejecutar dos veces y una falla a mitad se deshace por completo. Funciona con la cuenta limitada `inventariocpr_app`, que no puede borrar mantenimientos.
- **Reversión recomendada:** volver a publicar el código anterior y **dejar las tablas**. Se comprobó que el código de `main` lee, guarda y no altera los mantenimientos sobre la base migrada. No se pierde nada.
- **Reversión de la base (`Down`)**: la estructura vuelve a ser idéntica y no se pierde ninguna fila anterior, pero **se eliminan para siempre** mantenimientos, gastos, actividades, frecuencias, listas y registros de evidencias. Quedan las inspecciones creadas por mantenimientos, sus filas de auditoría y los archivos de evidencia ya sin referencia. Volver a aplicar la migración no recupera los datos: solo un respaldo. Además, esta versión de la aplicación no inicia sobre una base revertida, así que primero se publica el código anterior.

**4. Falla del almacenamiento de evidencias.** Cinco escenarios, con foto y con PDF: el almacenamiento no responde; guarda pero se pierde la respuesta; la base rechaza el registro; se corta la conexión con la base justo después de guardar; y la base queda inaccesible un tiempo.
- No queda evidencia a medias ni archivo sin dueño; el mismo archivo se reintenta con la misma solicitud y no se duplica. Si el archivo no se puede borrar en ese momento, se reintenta tras la siguiente subida correcta. Nunca se borra un archivo que la base reconoce.
- **Error encontrado y corregido:** adjuntar una evidencia, agregar un gasto o usar otra ventana borraba lo escrito sin guardar en el formulario. Ahora se conserva.
- **Error encontrado y corregido:** el almacenamiento local podía dejar un archivo a medio escribir.

**5. Aviso `_session` en WebKit.** No es un problema funcional. Cada página comprueba la sesión al abrirse; si se abandona antes de la respuesta, WebKit cancela esa consulta y lo escribe en la consola. Aparece una vez por sesión en las pruebas, porque el script sale de la página de inicio apenas entra. Esperando a que cada página cargue: 0 avisos. Tras el aviso, la página y los diálogos funcionan, y sin sesión se vuelve al acceso como corresponde. Chromium cancela igual, pero no lo muestra. `app-start.js` no se modificó.

### Verificación

- **Suite completa Release:** 257 aprobadas, 0 fallidas, 10 omitidas (exigen Neon) de 267, en modo normal y en modo servidor UTC.
- **Matriz por elemento** (contención, solapamientos, Axe), 13 pantallas × 9 anchos: Chromium 117/117. WebKit 114/117 en la primera pasada: las tres diferencias fueron el botón «Exportar» medido mientras pasaba de desactivado a activo, comprobado aparte. La pantalla «sin información histórica» y los formularios se repitieron tras un ajuste de espaciado: limpios en ambos.
- **Recorridos en Chromium** a 1440×900 y 390×844: aviso de repetido, consulta del existente, confirmación; fallas de foto y PDF, reintento y texto conservado tras guardar y recargar.

### Límites

- *(Resuelto el 21/12, sección 12.)* **Los respaldos aún no incluyen los archivos de evidencias.** `InventarioCPR.Operations` copia las tablas del módulo, pero solo descarga las fotografías de activos (`photo_evidence`). Conviene resolverlo antes de guardar evidencias reales.
- *(Resuelto el 21/12, sección 12.)* Si el servidor se apaga justo después de guardar un archivo y nadie reintenta, puede quedar un archivo privado sin referencia: la lista de limpieza está en memoria (la clave queda en el registro del servidor).
- El borrado y la subida en Cloudinary real no se ejecutaron; tampoco Safari real, iPhone ni cámara física.

## 12. Mejoras previas a la integración, 21/12/2026

Pedidas por el usuario tras autorizar el commit local. Todo en local, con datos ficticios.

**1. Respaldo de evidencias.** `InventarioCPR.Operations` respalda fotos iniciales, durante y finales, facturas, comprobantes, informes y PDF.
- Van cifradas en la carpeta compartida `evidencias`, junto a `fotos`; cada una se descarga una sola vez.
- El respaldo guarda a qué mantenimiento pertenece cada archivo, su tipo, tamaño y huella SHA-256.
- `verificar` abre cada archivo y nombra el que falta o está dañado, con su mantenimiento.
- `restaurar` recupera la base y los vínculos. `comprobar-archivos` compara la base con el almacenamiento y `reponer-archivos` vuelve a subir solo lo que falta, sin reemplazar nada.
- Un respaldo con un solo archivo ausente termina con «ADVERTENCIA: RESPALDO INCOMPLETO» y código de salida 2, nunca 0.

**2. Archivos sueltos.** La lista de limpieza ya no está en memoria: es la tabla `maintenance_uploads` (migración aditiva `20261221144956_MaintenanceUploadJournal`).
- Cada archivo se anota **antes** de enviarlo. Al guardar la evidencia, la anotación se confirma en la misma transacción.
- Un proceso en segundo plano revisa las anotaciones sin confirmar con más de 24 horas y elimina el archivo solo si ninguna evidencia lo usa. La anotación queda marcada, así que una subida lenta que llegue tarde no puede vincular un archivo ya eliminado: usa otro nombre.
- Lo que no está anotado no se toca. Los archivos anteriores a esta versión y los vinculados quedan fuera de la limpieza.

**3. Celular.**

| Pantalla (390 × 844) | Antes | Después |
|---|---|---|
| Mensual: distancia hasta el primer mantenimiento | 1343 px | 734 px |
| Anual: alto total | 11293 px | 1500 px |

- Cabecera con «Programar» y «Registrar» juntos; Reportes, Exportar y Programación masiva en el menú ⋮.
- Búsqueda y «Filtros (n)»; los demás filtros se abren en un panel y conservan su valor al cerrarlo o girar el equipo.
- Cuatro indicadores prioritarios y «Ver todos». Las cinco listas se eligen en un selector.
- Anual: «Resumen por mes» (doce filas que se abren con sus activos) y «Vista detallada» con las tarjetas anteriores.
- En computadora y tablet solo cambian los indicadores: el primer mantenimiento queda 27 px más abajo a 1440 y 52 px a 768.

**4. Indicadores.** Bloques separados «Del mes» y «Acumulado de meses anteriores». Antes, el resumen mostraba «En proceso 4» y «Vencidos 10» junto a los datos de diciembre, aunque del mes eran 3 y 1. Los acumulados abren su lista (`lista=en-proceso`, `lista=vencidos`).

**Errores encontrados y corregidos**
- Los cancelados se restaban dos veces en los gráficos del resumen y en el total anual, lo que inflaba el cumplimiento.
- «Exportar» desde «Vencidos de meses anteriores» incluía también los del mes en curso.
- En el resumen por mes, un trabajo de agosto hecho en septiembre mostraba solo la fecha de septiembre; ahora dice «realizado 01/09/2026».

### Verificación

- **Suite completa Release conjunta** (incluye Historial de asignaciones): 277 aprobadas, 0 fallidas y 10 remotas omitidas, tanto en modo normal como en UTC. Detalle de la revisión posterior en §13.
- **Ciclo real con la herramienta**, sobre una copia local con 12 evidencias de las seis etapas y 38 fotos sin origen: respaldo anunciado incompleto por las fotos (salida 2); base nueva recuperada con filas y contadores idénticos; almacenamiento vacío detectado (12 ausentes, con su mantenimiento); 12 repuestas, idénticas byte por byte y con los mismos vínculos; un archivo dañado y otro borrado, detectados por nombre; un respaldo alterado, rechazado.
- **Interrupción real:** se subieron evidencias y se terminó el proceso del servidor a la fuerza con dos cargas en curso, una con el archivo ya guardado. Quedó 1 archivo suelto y ningún registro a medias. Al reiniciar, la limpieza lo eliminó y conservó los 10 vinculados. Los mismos envíos se reintentaron sin duplicarse. Para la prueba se redujo el margen de 24 horas a 5 segundos.
- **Migración nueva** sobre una copia de una base existente: 51 tablas iguales por contenido.
- **Matriz por elemento** (contención, solapamientos, Axe), 18 pantallas × 6 tamaños: Chromium 108/108, más 36/36 a 320 y 640. WebKit 106/108: las dos diferencias son el botón «Exportar» medido mientras estaba desactivado por la carga.
- **Recorrido en celular** en Chromium y WebKit con administrador, y en WebKit con Consulta: filtros, giro de pantalla, cinco listas con la misma cantidad que su indicador, descarga, teclado y regreso. Sin errores de página.

### Límites

- **Cloudinary real:** probado después, con archivos ficticios: ver sección 14.
- Tampoco iPhone físico, Safari real ni cámara. WebKit es el de Playwright.
- **Dos bases no deben compartir el mismo almacenamiento.** Si se clona la base (rama de Neon o vuelta atrás) y ambas usan el mismo Cloudinary, la limpieza de la copia podría tomar por suelto un archivo que la otra confirmó después. La copia debe usar otra carpeta o cuenta.
- Las anotaciones de subida no viajan en el respaldo: un archivo suelto anterior a una recuperación queda en el almacenamiento, sin afectar a ningún registro.

## 13. Auditoría conjunta local — 21/12/2026

Se compiló una copia aislada de los tres proyectos, incluidos los archivos nuevos de ambas sesiones. Release: 0 advertencias y 0 errores. PostgreSQL de pruebas en 127.0.0.1:55443 y almacenamiento ficticio.

- **Limpieza periódica:** el código usaba una hora. Ahora espera más de 24 horas tanto para envíos interrumpidos como para retiros pendientes y vuelve a comprobar la antigüedad bajo bloqueo por si hubo un reintento. Las pruebas comprueban el límite exacto y el minuto siguiente. La compensación inmediata de un envío fallido o duplicado es independiente de la revisión periódica.
- **Concurrencia:** con 59 evidencias, dos envíos distintos podían ocupar la última plaza. Se vuelve a comprobar el límite bajo el bloqueo del mantenimiento después de descartar duplicados. La prueba con dos instancias verifica 60 vínculos y 60 archivos.
- **Respaldo y migraciones:** pasaron las pruebas de recuperación, archivos dañados y faltantes, permisos, comparación y doble ejecución de los dos scripts de mantenimiento, sin migraciones ni cambios de modelo pendientes. La prueba de rutas de respaldo usa un directorio Git simulado y un destino externo; antes dependía de ejecutar la suite dentro del repositorio. Los ensayos manuales de consola y terminación del servidor de §12 son evidencia anterior, no se repitieron en esta ronda.
- **Después de la suite completa:** se corrigió la flecha aislada del mes a 360 px, se ajustó el tamaño de los indicadores móviles a la escala de diseño y se reutilizaron las etiquetas de Mantenimiento para los movimientos del historial de asignaciones. Nueva compilación limpia y 49/49 pruebas dirigidas de ambos módulos.
- **Navegadores:** 8 estados (resumen, mensual, anual, vencidos anteriores, en proceso anteriores, filtros abiertos, año expandido y vista detallada) × 7 anchos (320, 360, 390, 768, 1024, 1440 y 1920) × Chromium/WebKit: 112/112 sin hallazgos de contención, solapamientos o Axe tras estabilizar la carga. En WebKit se observó el aviso `_session` al navegar. Recorridos táctiles emulados con Administrador en ambos motores y Consulta en WebKit: filtros, rotación, coincidencia de las cinco listas, agosto por teclado y regreso. Descarga comprobada con Administrador. Historial de un activo ocupado y apertura de movimientos por teclado: 12/12 sin desbordes internos ni alertas de historial. El anfitrión reutilizado no conserva las fotos ficticias en memoria al reiniciar; esas miniaturas no se validaron en el recorrido de historial.
- Capturas locales temporales: `%TEMP%\opencode\icpr-visual\shots`. Siguen vigentes los límites de §12.

## 14. Prueba con Cloudinary real — 21/12/2026

Pedida por el usuario («Sí, empieza») después del commit `69710c9`; commit local autorizado el 21/12 («Sí, autorizo»), sin push. Solo archivos ficticios, base PostgreSQL local desechable y cuentas ficticias. Sin Neon, sin Render y sin cambiar la configuración ni las claves de Cloudinary: el servidor de prueba leyó solo las tres claves de Cloudinary de los User Secrets del proyecto, sin mostrarlas.

- **Carpeta:** `inventariocpr-pruebas/validacion-mantenimiento-20261221`, propia de esta prueba. Las fotos de los activos sembrados siguieron en memoria; solo las evidencias fueron a Cloudinary.
- **Archivos:** una imagen de degradado de colores (`foto-final-ficticia.png`, 320×240) y un PDF vacío de una página (`factura-ficticia.pdf`, 193 bytes).

### Dos fallos encontrados y corregidos (`MaintenanceFileStorage.cs`)

1. **El nombre de los PDF.** Cloudinary guarda un documento pedido como `…/id` con el nombre `…/id.pdf`. La aplicación comparaba con el nombre sin extensión: daba la subida por no confirmada («No se confirmó la subida del documento»), dejaba el archivo suelto y tampoco habría podido leerlo ni borrarlo. Ahora todas las llamadas usan el nombre con extensión (`RawId`). Las imágenes no cambian.
2. **La lectura de los PDF.** La cuenta rechaza los PDF en sus direcciones de entrega, aun firmadas (401, «deny or ACL failure»): es un bloqueo de seguridad que la cuenta trae por defecto y que **no se cambió**. Se leen ahora con la descarga privada de Cloudinary (`api.cloudinary.com`, firmada con la clave y válida cinco minutos). Esa dirección solo la usa el servidor.

Ningún PDF se había guardado nunca en Cloudinary: el módulo no está publicado. La prueba `MaintenanceStorageNameTests` fija la regla del nombre.

### Resultados, después de corregir

- Subida desde la pantalla del mantenimiento: imagen y PDF registrados, **privados** (`authenticated`) y en la carpeta de validación. La base y Cloudinary tienen los mismos nombres.
- **Respuesta perdida** (el archivo se guarda y la respuesta no llega): avisa, el reintento confirma uno nuevo sin errores y el archivo sin confirmar se borra solo. Al terminar quedan en Cloudinary solo los confirmados.
- **Lectura** por la aplicación: imagen, miniatura y PDF con estado 200; el PDF vuelve idéntico al original y la imagen con el mismo SHA-256 guardado. Consulta puede verlos. Sin sesión no se entregan, y las direcciones públicas sin firma de Cloudinary los rechazan.
- **Limpieza:** con el margen reducido a 20 segundos, borró de Cloudinary los dos PDF sueltos que dejó el primer intento, antes de corregir, y conservó los confirmados.
- **Herramienta de operaciones** con Cloudinary real: el respaldo trajo las 5 evidencias, sin faltar ninguna; avisó como incompleto solo por las 38 fotos sembradas en memoria, como se esperaba. Se verificó y se recuperó en una base local vacía; «comprobar-archivos» encontró las 5. Se borraron en Cloudinary una imagen y un PDF: los detectó como faltantes y «reponer-archivos» los volvió a subir. La aplicación lee las 5 idénticas, también las repuestas, que tienen una versión nueva en Cloudinary.
- Una comprobación hecha casi al mismo tiempo que un borrado todavía vio el PDF; minutos después lo vio faltar. Cloudinary tarda un momento en reflejar un borrado.
- Suite completa: 294 aprobadas, 0 fallidas, 10 omitidas (remotas), con la prueba nueva.

### Archivos ficticios que quedan en Cloudinary

Se conservan, como pide la regla de fixtures, hasta que el usuario autorice retirarlos. Están en la carpeta de validación:

- `inventario/mantenimientos/43b3d2381e5943a892a4fbfc8d36a125/5dbb255f5254446fb7c6221ec724b120-2` (imagen)
- `inventario/mantenimientos/e6434c986b9b43c19bfb489af833c957/8d41af5d46554513b8e07a1c82033d93-2` (imagen)
- `inventario/mantenimientos/e6434c986b9b43c19bfb489af833c957/7c1b5988a92c4f6193342a722afa5cfa-2.pdf` (PDF)
- `inventario/mantenimientos/b42d219d123445eb84ace931b0ae3998/0824512d53de49f88e563695fa8addbd-2` (imagen)
- `inventario/mantenimientos/b42d219d123445eb84ace931b0ae3998/3df484b20e364deb9d9ecd401f696f22-2.pdf` (PDF)

### Límites

- Solo Chromium en computadora para la subida; el almacenamiento no depende del navegador. Sin iPhone, Safari real ni cámara física.
- Base local, no Neon: la migración de Mantenimiento sigue sin aplicarse en Neon de pruebas.
- La cuenta de Cloudinary es la misma que usa Render para pruebas. Producción debe usar su propia carpeta, como ya exige `PRODUCTION_SETUP.md`.

## 15. Ensayo previo a la actualización de Neon de pruebas — 21/12/2026

Código `3a8d087`. Solo lectura en `test-migracion-inicial`, rama `br-flat-smoke-b4kdmosq`, endpoint `ep-raspy-dream-b476uukh`, base `neondb`. Confirmados los identificadores de rama y endpoint desde PostgreSQL, TLS del cliente activo con `VerifyFull` e identidad `Pruebas`. `estado` y el historial confirman que `SerialIllegible` e `InventoryColumnPreferences` ya están aplicadas. Solo faltan `20261218162649_MaintenanceModule` y `20261221144956_MaintenanceUploadJournal`.

- `comprobar-archivos`: 50 de 50 fotografías presentes e intactas. 95 activos y borradores, 13 empresas y una cuenta de aplicación. El rol de PostgreSQL `inventariocpr_app` no existe: `actualizar` no lo crea y sus permisos no se pueden verificar.
- Ensayo con `Database.ReadAsync` y `Database.LoadAsync` de Operations. Copia temporal en memoria, huellas verificadas, restaurada en la base local vacía `icpr_ensayo_9ef5cefe1ce44bd9ac9d564102e7fd6d`. Neon 18.7 y PostgreSQL local 17.4: 675 elementos de estructura sin diferencias antes de actualizar. Se conservó la base de ensayo y se detuvo el servidor local.
- `actualizar` solo en la copia local: 46 tablas y 1705 filas previas conservadas, 3 contadores iguales. Los historiales se comparan por identificador de migración. Resultado: 55 tablas, 1713 filas (6 frecuencias y 2 entradas de migración nuevas), cero pendientes. Sin eliminaciones de elementos de estructura anteriores.
- El usuario aplazó la creación de una clave de respaldo. No se ejecutaron `respaldar` y `verificar` ni se generó un archivo recuperable con fotos y certificados. No iniciar la aplicación sobre la copia con el almacenamiento compartido de Neon. El ensayo terminó sin cambios remotos.

## 16. Actualización de Neon de pruebas — 21/12/2026

El usuario autorizó expresamente aplicar los dos cambios sin respaldo cifrado tras revisar §15. La excepción se limita a esta operación de pruebas. Se reconfirmaron la rama `br-flat-smoke-b4kdmosq`, el endpoint `ep-raspy-dream-b476uukh`, `neondb`, identidad `Pruebas`, TLS activo en el cliente con `VerifyFull` y las dos migraciones exactas.

- `InventarioCPR.Operations actualizar` aplicó `20261218162649_MaintenanceModule` y `20261221144956_MaintenanceUploadJournal`. Una nueva conexión confirmó ambas en el historial y cero pendientes.
- La herramienta y una comparación adicional de antes y después confirmaron la conservación de las 46 tablas anteriores, 1705 filas y 3 contadores. Para los historiales se compararon los identificadores previos. Se conservaron los 675 elementos de estructura anteriores. Total: 55 tablas y 1713 filas. Las 8 filas nuevas son 6 frecuencias y 2 registros de migración.
- Se mantienen 95 activos y borradores, 50 referencias fotográficas, 13 empresas y 1 cuenta de usuario. Cero mantenimientos y evidencias. Los archivos se comprobaron antes del cambio (§15).
- El rol de PostgreSQL `inventariocpr_app` seguía ausente tras actualizar. No se creó ni se probaron permisos con esa cuenta. Sin cambios de credenciales, Data Protection, Cloudinary o Render, sin despliegue ni pruebas de escritura desde la interfaz remota.

## 17. Recorrido funcional autorizado — 21/12/2026

Aplicación de prueba por HTTPS local, inventario en la rama de §16 y Cloudinary real. Identity en PostgreSQL local con cuentas ficticias de los tres perfiles; sus nombres e identificadores quedan en la auditoría de pruebas. No se validaron la sesión de Render ni la cuenta limitada de PostgreSQL. Para esta prueba se usó la conexión de migración con TLS VerifyFull. Se comprobó la identidad de rama, endpoint y base antes de cada ejecución. El anfitrión no ejecutó el proceso de limpieza.

- Activo de `ASSIGNMENTS_NEON_VALIDATION.md`: `VALIDA_ASIG_DFB5860FEE_LAPTOP` (`c0cb6690-56c7-4e8a-988c-09c302d5b4c8`). Correctivo ficticio `MNT-000001` (`0210147d-217f-4ce8-8dd7-3ca7f319f58b`), motivo `VALIDA_MNT_AA17`. Administrador lo registró en proceso. La primera espera de 25 s venció al cargar el detalle; se comprobó su persistencia y se reabrió por ID sin repetir el alta. Sistemas agregó dos gastos, dos evidencias y lo completó sin actualizar la condición del activo. Revisión final 3, sin inspección vinculada.
- Repuesto `409005a6-acf4-48b6-89e2-e759abcb49b9`: 2 × Bs 12,50. Mano de obra `66d67d32-a54d-449e-ad3f-f3cb13422685`: Bs 50,00. Los CSV de gastos por activo, empresa y categoría, historial, planificación mensual y anual coincidieron en Bs 75,00. Consulta también descargó gastos por activo.
- Carpeta `inventariocpr-pruebas/mnt-neon-2112-aa17`: foto final `57643685-b452-4973-b609-0d935754b2d1` (9744 bytes) y factura ficticia PDF `16b6db80-8a84-4911-abfc-130ab7676336` (18673 bytes). Ambas cargas confirmadas. Relectura de originales y miniatura correcta; PDF idéntico al enviado. Sin sesión, redirección al acceso. Consulta pudo leer y el servidor denegó su intento de subir la misma foto. Conservar los datos y archivos ficticios.
- Comparación con las huellas iniciales: cambiaron las tablas de mantenimientos (0→1), gastos (0→2), adjuntos (0→2) y operaciones (235→241, seis acciones del correctivo). `maintenance_uploads`, excluida por diseño de las huellas, se comprobó por separado: dos confirmadas. Sin cambios en activos, inspecciones, custodias, personas ni cuentas remotas. Historial del activo: responsable actual y dos períodos anteriores; la persona inactiva `c3162354-e55a-4a62-9964-941a87e1f4dd` muestra el mismo equipo en un período vigente y otro anterior.

### Correcciones locales posteriores a `3a8d087`

Revisión del 22/12: el usuario confirmó que otra sesión ejecutó la suite completa con estas correcciones (295 aprobadas, 0 fallidas y 10 remotas omitidas). No se modificó el código ni se repitió la suite durante la revisión para el commit local.

- El filtro no encontraba códigos con `_`. Se indicó el escape explícito de `ILIKE` para código, nombre y serie. La regresión de listado y CSV con `_`, `%` y `\` falló antes y pasó después. 39 pruebas dirigidas de mantenimiento y almacenamiento aprobadas en PostgreSQL local.
- El detalle completado recalculaba la casilla de inspección a partir de las condiciones escritas. Ahora muestra el hecho registrado según `ConditionUpdated`. Se comprobó visualmente el caso sin inspección; el caso con inspección se cubrió en pruebas de servicio.
- Un código largo extendía la tabla mensual 24 px más allá de la pantalla a 1440 px. Se permite ajustar códigos y columnas opcionales y se mantienen juntas las flechas de período a 390 px. Tras compilar en Release, Chromium y WebKit a 360, 390, 768, 1024, 1440 y 1920 px: texto de condición dentro del panel y tabla o tarjetas mensuales sin desborde en los elementos medidos. Impeccable sin avisos en los dos archivos visuales. Capturas temporales en `%TEMP%\opencode\mnt-live2112`. Dispositivos emulados, no Safari ni iPhone físicos. Sin publicación.
