# Módulo de Mantenimiento — 18/12/2026

Estado: **implementado y verificado solo en local.** Sin commit, sin push, sin Render, sin Neon. La migración se probó únicamente en bases PostgreSQL locales desechables (127.0.0.1:55443).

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
- **Cloudinary real no probado:** las evidencias usaron el almacenamiento local de desarrollo. La implementación de Cloudinary reutiliza la configuración autenticada existente, pero no se ejecutó.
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

- **Los respaldos aún no incluyen los archivos de evidencias.** `InventarioCPR.Operations` copia las tablas del módulo, pero solo descarga las fotografías de activos (`photo_evidence`). Conviene resolverlo antes de guardar evidencias reales.
- Si el servidor se apaga justo después de guardar un archivo y nadie reintenta, puede quedar un archivo privado sin referencia: la lista de limpieza está en memoria (la clave queda en el registro del servidor).
- El borrado y la subida en Cloudinary real no se ejecutaron; tampoco Safari real, iPhone ni cámara física.
