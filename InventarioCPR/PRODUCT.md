# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

El usuario principal es el personal de Inventario/TI del consorcio publicitario. Necesita conocer activos registrados, disponibilidad segun custodias, responsables y empresas/areas sin confundir esos conceptos. Las empresas se configuran en catalogo; no se presumen sus denominaciones legales ni relaciones societarias.

## Product Purpose

InventarioCPR controla activos fisicos empresariales, sus responsables, condiciones y evidencias durante toda su vida util. El administrador diseña cada ficha desde una categoria vacia, con caracteristicas simples, bloques especializados y grupos normales/repetibles. Ningun nombre o perfil impone campos. El exito consiste en mantener un expediente digital permanente y trazabilidad historica confiable de cada activo.

## Positioning

Cada activo se trata como un expediente permanente: las nuevas asignaciones, condiciones, fotografias, movimientos, mantenimientos y gastos agregan historia sin reemplazar los registros anteriores.

## Operating Context

Es una herramienta empresarial interna utilizada desde escritorio, tablet y celular. Inventario registra expedientes y fotografias privadas; empresas/asignaciones ya publicadas permiten consultar Libre/Ocupado y gestionar custodia auditada. La publicacion de cada fase y su esquema se autorizan por separado; las capturas y datos de prueba no se presentan como hechos empresariales.

## Capabilities and Constraints

- **Área efectiva única (publicada 07/12):** una sola Área por activo, la del responsable si está ocupado y la propia si está libre; al devolver queda sin área. Sin migración ni cambios remotos; ver `EFFECTIVE_AREA.md`.
- **Tabla de Inventario sin recortes (publicada 07/12):** la tabla de escritorio y la etiqueta de condición muestran todos los textos completos, sin elipsis; las filas crecen según el contenido. Ver `INVENTORY_TABLE_CONTAINMENT.md`.

- **Listado de Asignaciones:** activos definitivos visibles al entrar, búsqueda dinámica por identidad y relaciones, filtros y paginación de PostgreSQL. El listado se actualiza al regresar de la gestión sin perder los filtros. Evidencia local en `ASSIGNMENT_ASSET_LIST.md`.
  - Funcionalidad aprobada; refinamiento visual07/12 implementado localmente: controles compactos y prioridad al primer activo, datos habituales/extremos comprobados en seis tamaños y dos motores. Barra global conservada. Diseño aprobado y publicación autorizada por el usuario el 07/12.

- **Edición contextual de activos:** desde el expediente se corrige la ficha de la persona o se cambian vínculos del activo y ubicación con auditoría. Transferencia y devolución conservan su significado; se mantiene el expediente amplio. Implementación local sin publicar, ver `ASSET_CONTEXT_EDITING.md`.

- **Tarjetas de inventario, corrección local04/12:** identidad con foto solo en cabecera, datos largos a ancho completo, etiquetas compactas y acción de expediente sin superposiciones/controles anidados. Conserva tabla escritorio e información/custodias/fotos; Chromium/WebKit26 seis tamaños y medición por elemento.48inspeccionesde matriz+38suplementarias sin incidencias de tarjetas,24aperturasexactas,PNGtabla1440idénticos. Reporte/límites en `INVENTORY_CARDS_RESPONSIVE_REVIEW.md`; sin cambios remotos, migraciones, staging/commit/push hasta revisar capturas.

- **Categorías y subcategorías (10/12/2026):** dos niveles opcionales, por ejemplo Muebles › Sillas. Las categorías existentes se pueden mover dentro de una principal sin cambiar sus activos. Las principales se expanden y contraen en Categorías. Ver `SUBCATEGORIES.md`.
- **Uso con datos reales:** todavía no iniciado. El código está preparado. Pasos en `PRODUCTION_SETUP.md`.
- **Cuentas:** cada persona cambia su contraseña; el administrador crea, restablece, desactiva y reactiva cuentas. Ver `SECURITY.md`.
- **Corrección WebKit26 de Categorías:** primer lote de render fallaba por atributo literal `@oncancel:preventDefault` emitido por Razor y rechazado por WebKit26.0. Corregido con cancelación nativa sincrónica y controlador C# de descarte; categorías/asignaciones preservados. Antes falla y después funciona en motor26.0/seis tamaños,119/0/10suite y regresiones del árbol compilado. Se retiró la mitigación de transporte por plataforma; todos usan negociación SignalR normal. `CATEGORY_SAFARI_RECOVERY.md` conserva causa/evidencia e hipótesis superadas.

- **Recuperación de Categorías/Safari:** inicialización Interactive Server protegida ante fallos de módulo JS, reintento real sin perder circuito ni datos cargados, diagnóstico de servidor y foco de opciones sin importación redundante.20checks locales WebKit/Chrome y suite112/0/10; reproducción controlada del defecto en Render sin guardar cambios. No se confirmó la causa exacta del iPhone físico por ausencia de sus logs; límites en `CATEGORY_SAFARI_RECOVERY.md`. Publicación GitHub autorizada, sin cambios empresariales/esquema/credenciales.

- **Registro compacto aprobado03/12/2026:** completo/rápido/edición y preview compartido con altura según contenido, campos consistentes, fichas0/1/3/10/20 y bloques/grupos claros. Identidad CPR y reglas de códigos/borrador/foto/historia intactas. Usuario revisó/aprobó comparativas y autorizó commit/push tras Release/secretos. Evidencia local112/0/10suite,122checksUI más18deacabado(color/disabled/iconocierre/backdrop), revisión Impeccable/delta ship; `REGISTRATION_LAYOUT_REVIEW.md`. Sin nuevas migraciones ni cambios Neon/Cloudinary/DP/credenciales/Render.

- **Asignaciones contextuales, validación real03/12/2026:** Activo→Empresa→Responsable→Confirmar; catálogos contextuales, trabajador sin área y área sin departamento, misma usuaria explícita, inspección formal opcional y clasificación/custodia atómica. MigraciónContextualAssignments aplicada solo a la rama autorizada de pruebas, suite122/0/0 y102checksUI reales en seis tamaños; conservación44tablas, Impeccable fresco/delta ship. Commit/pushmain autorizado tras verificaciones, sin cambios Render/credenciales/DP/limpieza. Todos los datos actuales confirmados ficticios; excepción de backup para migraciones ordinarias de pruebas no se extiende a datos reales/production. CONTEXTUAL_ASSIGNMENTS.md registra evidencia, comparación y límites; cifras locales anteriores son históricas separadas.

- **Validación real UX posterior01/12:** simplificación aprobada con114/0/0y84checksUI en Neon/Cloudinary; nueva migración aplicada solo a la rama autorizada de pruebas,44tablas y datos previos conservados. Código preparado para publicaciónmainautorizada, sin modificación de configuraciónRender/DP/credenciales. Recorridos reales de usuario forman parte permanente del criterio de terminación; detalles y fixtures en `SIMPLIFIED_UX_NEON_VALIDATION.md`. La evidencia local de la siguiente viñeta se conserva separada.

- **Extensión local01/12/2026:** nombres visibles sin identificadores manuales, códigos automáticos/manuales (automático predeterminado), prefijos configurables, editor contextual y preview inmediata, móvil con selección compacta, biblioteca buscable y guardado explícito. Conserva todos los módulos actuales. Nueva migración SimplifiedInventoryExperience preparada, no aplicada remotamente; no publicado.104pruebas locales/0fallidas/10omitidas y62checksUI. Detalle en `SIMPLIFIED_UX.md`.

- Blazor Web App con C#, ASP.NET Core e interactividad Interactive Server.
- Arquitectura monolitica modular con PostgreSQL/Entity Framework Core; Identity separado de los trabajadores y fotografias privadas en Cloudinary.
- Validaciones criticas en servidor, transacciones y conservacion del historial. Disponibilidad exclusivamente Libre/Ocupado derivada de custodia principal; empresas propietaria/usuaria y areas son independientes.
- Inicio, Inventario, Asignaciones y primera version de categorias publicados previamente en fb40096. Correccion de fichas completamente configurables validada con Neon/Cloudinary reales: migracion aditiva aplicada solo a test-migracion-inicial, suite107/0/0 y132checksUI; codigo aun sin publicar. CPU/RAM/discos conservan estructuras/historia y son bloques seleccionables, al igual que Marca/Modelo/Serie. Biblioteca actualizada explicitamente por categoria y duplicacion solo de configuracion. Evidencia en CONFIGURABLE_FORMS_NEON_VALIDATION.md. Lotes/stock siguen siendo futuros.
- **Mantenimiento (local 18/12/2026, sin publicar):** planificación mensual y anual de preventivos, correctivos, predictivos e inspecciones de activos definitivos; frecuencias por categoría con excepción por activo; registro del trabajo con lista de verificación, condición final, gastos exactos en bolivianos y evidencias (fotos y PDF); correcciones auditadas; pestaña en el expediente y reportes CSV. Detalle en MAINTENANCE.md.
- **Reutilizar características (Fase 1, aprobada 14/12/2026, en GitHub sin publicar en Render):** una ficha puede importar características de otra categoría o subcategoría eligiéndolas con el selector jerárquico. Solo se copia la configuración, el origen no cambia y los conflictos se muestran sin sobrescribir (RN-142, `FORM_IMPORT.md`). La herencia desde la principal (Fase 2) espera la revisión de la Fase 1.
- **Guardar en biblioteca (extensión local14/12):** acción contextual individual o selección múltiple desde la ficha. Configuración completa, grupos y bloques, origen/valores intactos, equivalentes sin duplicados y conflictos sin sobrescritura, con versiones existentes (RN-143). Bloqueo WebKit26 del árbol corregido sin quitar funcionalidades. Evidencia `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`; pendiente de aprobación visual, sin commit/push. Herencia continúa fuera de alcance.
- No deben presentarse acciones simuladas como si guardaran informacion.
- Las reglas confirmadas, propuestas y pendientes conservan la clasificacion de `BUSINESS_RULES.md`.

## Brand Commitments

- Nombre: InventarioCPR, sistema interno de Consorcio Publicitario.
- Voz profesional, directa y sobria.
- Identidad vinculante desde el 14/12/2026 (sustituye la paleta violeta #6D0DFF/naranja anterior): morado `#8642DA`, grafito `#1B232A`, hover `#7030BF`, selección `#F3EBFC`, fondo `#F5F6F8`, superficies `#FFFFFF`, texto secundario `#667085` y bordes `#E2E5EA`.
- Logotipo original de C&P con sus proporciones (`wwwroot/img/cp-logo.png`, recortado del original sin redibujar). Tipografía Inter e iconos Lucide; radio de 8 px; botones de 40–44 px y campos de 44 px; espaciado en múltiplos de 4 px.
- Sin emojis, sin degradados innecesarios y sin contenedores o bordes redundantes. El sistema vive en `wwwroot/css/design-system.css` y se documenta en `DESIGN.md`; los módulos nuevos lo adoptan en lugar de crear estilos propios.
- El resultado no debe sentirse decorativo ni saturado.

## Evidence on Hand

- Última simplificación UX: comparación equivalente localc29→nuevo con21→18clics,20→11entradas y9→0identificadores técnicos. Recorridos de creación/edición/duplicación/auto-manual/borrador/foto/detalle en escritorio y móvil, sin Neon/Cloudinary reales. Capturas y límites en `SIMPLIFIED_UX.md`. La validación real107/0/0 siguiente pertenece al código publicado anterior.

- Reglas y alcance: `BUSINESS_RULES.md`.
- Estado y decisiones del proyecto: `.opencode/MEMORY.md`.
- Las pruebas usan fixtures etiquetados: PostgreSQL local desechable y validacion remota autorizada exclusivamente en test-migracion-inicial. No inventar indicadores ni extrapolar esos fixtures a catalogos empresariales reales. Resultados y limites: `ASSIGNMENTS.md` y `ASSIGNMENTS_NEON_VALIDATION.md`.
- La primera version de categorias conserva evidencia local y real separadas en `DYNAMIC_CATEGORIES.md` y `DYNAMIC_CATEGORIES_NEON_VALIDATION.md`; se publico en fb40096 sin cargar catalogos empresariales definitivos. La correccion actual de ficha unificada permanece local y sustituye su limitacion de perfiles.
- La correccion de ficha unificada tuvo una etapa local y una posterior real autorizada:107pruebas aprobadas y132checksUI/42funcionales con Neon/Cloudinary. Estado en `CONFIGURABLE_FORMS.md`, esquema `CONFIGURABLE_FORMS_SCHEMA.md` y evidencia `CONFIGURABLE_FORMS_NEON_VALIDATION.md`.
- Preparacion de publicacion30/11 completada sin nuevas funcionalidades ni publicar. Build/PublishRelease correctos y esquema de tres contextos sin pendientes; Render privado requiere comprobacion del titular.59activos de prueba y5por confirmar identificados en `TEST_DATA_INVENTORY_20261130.md`; limpieza solo preparada. Comenzar uso empresarial requiere confirmar destino/catalogos/datos y autorizar publicacion; no hay catalogos definitivos inventados.

## Product Principles

- Preservar la historia antes que simplificarla mediante sobrescritura.
- Hacer visible el estado real de cada equipo sin mezclar dimensiones distintas.
- Priorizar claridad operativa y trazabilidad sobre ornamentacion.
- Desarrollar capacidades por etapas sin aparentar funciones aun inexistentes.
- Mantener accesibles las tareas frecuentes en cualquier tamano de pantalla.

## Accessibility & Inclusion

La interfaz debe permitir navegacion por teclado, foco visible, contraste suficiente, controles con nombres accesibles y adaptacion a escritorio, laptop, tablet y celular.
