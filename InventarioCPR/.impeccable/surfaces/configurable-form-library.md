---
version: 1
slug: "configurable-form-library"
primary_target: "Components/Categories/ConfiguredAssetFields.razor"
related_targets: ["Components/Pages/Categories.razor", "Components/Categories/FormSpecificationEditor.razor"]
---

# Ficha totalmente configurable por categoría

Mode: Operate. Corrección aprobada del sistema existente: ningún nombre/perfil impone campos; usuario eligió biblioteca versionada aplicada por categoría y grupos de un nivel, repetibles. No volver a preguntar decisiones.

## Direction contract

THESIS: una categoría nueva es una ficha vacía; todo campo visible lo agrega el administrador, incluido el bloque RAM. Eliminar la imposición Computer/General.

OWN-WORLD: CPR violeta, Aptos/Segoe UI y superficies blancas/bordes/control nativo existentes. Extensión funcional, no rediseño de identidad ni nuevos tokens.

STORY: categoría vacía → agregar simple/biblioteca/bloque/grupo → ordenar/validar → ver el mismo formulario → capturar. Duplicar copia configuración, jamás bienes o valores. Desactivar retira controles, conserva datos.

FIRST VIEWPORT: Categorías y Biblioteca reutilizable como dos tareas, Datos/Características/Vista previa dentro de categoría. En móvil primero categoría seleccionada y Cambiar categoría; catálogo buscable solo cuando se solicita. Nueva categoría en flujo normal, barra seleccionada compacta. Editor contextual enfocado con preview y Guardar/Cancelar visibles; grupos de un nivel y botones de filas accesibles.

FORM: nombres visibles primero, identidades internas automáticas/estables por servidor y técnicas solo en avanzado; código patrimonial automático predeterminado o manual, asignado únicamente al guardar. Renderizador compartido para preview/rápido/completo/edición; bloques especializados adaptan almacenamiento anterior. Ventana amplia de expediente conservada. seed: none (brief-pinned correction).

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance

## Reutilizar desde otra categoría (Fase 1, 14/12/2026)

STORY: ficha destino → Agregar desde biblioteca → «Desde otra categoría o subcategoría» → elegir origen con `CategoryPicker` → ver cada característica con su estado → elegir todas o algunas → Importar N → mensaje que confirma que el origen no cambió.
FORM: filas con casilla nativa y resumen (tipo, campos del grupo, repetible, obligatoria); `StatusBadge` Disponible/Conflicto/Ya está en esta ficha; nota del conflicto bajo el nombre. Sin tokens nuevos ni componentes nuevos.
RULES: solo configuración, nunca valores; mismo nombre no basta; conflictos visibles y no importables; todo o nada (RN-142, `FORM_IMPORT.md`).

## Verificación local

Correccion de recuperacion Categorias/Safari: fallo de descargaJS capturado antes de rompercircuito, estado/error/reintento conpatrones existentes; loaded/readylifecycle yguardias singleflight, URLretryreal;foco deopciones viaElementReference.20checkslocalesWebKit/Chromeincluyenfallopersistente/recuperacion/editor/libraryyseis tamaños,reviewfrescoSHIP. ReproduccionRenderconbloqueobrowser,sinmodificardatos. No causaexactadel iPhoneconfirmada/logsprivadosRendernoaccesibles;documentarhonestamente enCATEGORY_SAFARI_RECOVERY.md.

Correccion visual local03/12/2026: renderercompartido con rejilla real de simples2cols/1movil, largos/bloques/grupos ancho completo, controles44px alineadosinicio, asteriscos accesibles/ayudas no vacias. Preview y captura con0/1/3/10/20campos y ocho tipos verificados en seis tamaños;RAM3modulos/discos3/gruporepetible3filas, historial/valores intactos.122checksUI(108+14) y15flows agrupadosdesktop/tablet/movil, suite112/0/10local;Impeccablefresco/deltaship. Evidencia REGISTRATION_LAYOUT_REVIEW.md; ninguna integracion/modelo/migracion modificada ni commit/push. Las alturas850px y resultados de las viñetas siguientes son historicos y quedan superados para registro por la nueva altura intrinseca.

Posteriormente usuarioaprobo diseño ypublicacionmaintrasRelease/secretos. Ajustepuntualdisabled/readonlyutilizaelmismopatrón enlainterfazcompartida:superficieeditableblanca,disabledlienzotextomutedbordediscontinuo,readonlylienzo.18checksdeacabadoen6sizesyreviewerdeltaship;no nuevosrequisitosniserviciosremotos. Lasnotassincommit/pushanterioresdescribenlafaseinicial.

Extensión UX01/12:104aprobadas/0fallidas/10remotas omitidas de114;62checksestado/viewport, seis tamaños, Axe0/overflow0/pageErrors0. Recorridos desktop/móvil de5campossinclaves,opcionesEnter,editar/cancelguard,copia,auto/manual/foto/borrador/detalle;comparaciónequivalente21→18clics20→11entradas9→0claves. Revisor corrigióSiguienteexigiendocódigoautoantesdeasignar yCSSquick28remtardío;delta shipcon850pxmedidos y4casosfullincompletosin guardar. Biblioteca homónima conserva identidades, gruporepetible sinclaves probado, carga/auditoría no reinicia preview al interactuar. Capturas ux-*, agregado ux-simplified-results.json; uso/migraciónpreparadasolonlocal SIMPLIFIED_UX.md. NoNeon/Cloudinary reales ni publicación de esta extensión; tokensDESIGNintactos.

Etapa local:78checks (60+18), seis tamaños, Axe0/overflow0/pageErrors0; selección explícita de subsección/lista compacta e historia expandida corregidas, ship. Posterior validación autorizada con Neon/Cloudinary reales:132checks únicos/42funcionales, seis tamaños, Axe0/overflow0/pageErrors0, suite107/0/0. Categoría vacía/tres campos/ocho tipos/bloques/grupos/versionado por categoría/copia/reclasificación/historia y compatibilidad aprobados. Revisor visual encontró P2 de códigos largos invadiendo editor a1440px: pistas/tarjetas encogibles y overflow-wrap:anywhere, recaptura6 y geometría de contención aprobadas; revisor delta ship/P2resuelto. Detector[], documentador DESIGN prosa sin tokens. Evidencia ignorada .impeccable/review/forms-neon-*, agregado forms-neon-final-results.json; informe CONFIGURABLE_FORMS_NEON_VALIDATION.md. Sin cámara física/Safari/nuevoRender.
