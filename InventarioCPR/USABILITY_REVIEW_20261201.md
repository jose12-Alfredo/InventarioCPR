# Recorrido real de usabilidad —01/12/2026

**Resolución posterior local:** el usuario aprobó implementar estas observaciones y ambas modalidades de código, con automático predeterminado. Implementación, comparación equivalente y capturas posteriores en `SIMPLIFIED_UX.md`. No volver a preguntar la elección automático/manual del último apartado. El contenido siguiente conserva el diagnóstico anterior; las mejoras posteriores todavía no se publicaron ni migraron a Neon.

Método: interacción directa en el navegador del sistema publicado, con login normal realizado por el titular; revisión independiente dual (A:`ses_dce085841ffe3oGfZacd5eKtMW`, B:`ses_dce05e375ffehzZoDuQSxleiSu`). Modo Operate. El usuario pidió modificar características de Laptop, crear Llaves con características y detectar pasos tediosos, en especial los códigos. No se implementaron cambios de aplicación, se publicaron commits ni se cambió configuración/credenciales; las escrituras siguientes se hicieron exclusivamente mediante la UI solicitada.

## Cambios efectivamente guardados

- **Llaves**, código administrativo `LLAVES`, ID`3e9a8014-cce8-4a78-aae9-d341285ce78a`, creada desde cero:
  - `acceso` — Acceso que abre, texto; ayuda para identificar puerta/ambiente/candado/vehículo.
  - `tipo_llave` — Tipo de llave, selección Puerta/Candado/Vehículo/Otro, cada opción con clave propia.
  - `copias` — Cantidad de copias, entero con mínimo1.
  - `maestra` — Llave maestra, Sí/No.
  - Los cuatro campos son opcionales. No se crearon claves/códigos de activos definitivos.
- **Laptop**, ID`4230a4b0-7421-4433-a7d9-868292467c82`:
  - Marca conserva su identificador, tipo y obligatoriedad; se agregó ayuda «Indique la marca del fabricante tal como aparece en el equipo.»
  - Nuevo campo opcional `pantalla`, «Tamaño de pantalla», decimal en pulgadas, con ejemplo de captura. No se alteraron valores de los activos existentes.
- Al probar el botón Guardar borrador con código vacío se guardó **un borrador incompleto de revisión**, ID`b5ed4821-e111-4179-88f7-59afeb650470`, nombre «Llave de oficina — recorrido sin guardar». Pese al nombre utilizado durante la prueba, **sí quedó guardado como borrador**; no es un definitivo, no tiene foto subida ni se cuenta en definitivos. Se conserva, no se eliminó.
- Se reabrieron las categorías desde la UI para comprobar persistencia de los cambios. Chrome quedó abierto en la vista previa de Llaves. No se borraron catálogos, datos de validaciones anteriores ni fotografías.

## Hallazgos prioritarios

### P1 — Identificadores técnicos obligan a trabajar como programador

Para crear una categoría con cuatro campos y una lista de cuatro opciones hubo que escribir **9identificadores técnicos**:1código de categoría+4claves de campo+4claves de opción, además de sus nombres visibles. Son distintos del código patrimonial de cada activo.

Se comprobaron errores reales al omitir código de categoría o identificador de campo. Las reglas de minúsculas/guion bajo se explican después de fallar. El editor limita a30caracteres, mientras el mensaje genérico menciona80.

**Propuesta:** sugerir/generar automáticamente las claves internas al escribir el nombre, garantizar unicidad en servidor, conservar identidad estable al renombrar y permitir override avanzado. Para selecciones, pedir normalmente solo las etiquetas y generar sus claves. No eliminar las identidades/FKs históricas ni regenerar claves existentes.

### P1 — El código patrimonial es válido como identidad, tedioso como carga manual universal

Registro rápido presenta Código único obligatorio vacío, sin sugerencia ni acción de generación. La explicación «Conserva el código original del equipo» es poco útil para una llave nueva. Al guardar borrador sin código, la operación **sí se permite**, conforme al flujo incompleto; no se rechazó ni finalizó. La etiqueta no aclara esa distinción localmente.

**Propuesta:** si existe etiqueta patrimonial, permitir escribir/escanear su código; si no, ofrecer uno automático único y editable antes de confirmar. Mostrar «Necesario para finalizar; puede quedar pendiente en borrador». Mantener unicidad, ID estable y código original de activos existentes. Acordar con el titular cómo identifica físicamente activos antes de definir una numeración automática.

### P1 — Editar obliga a buscar un formulario lejos de la acción

En Laptop, pulsar Editar Marca abre el formulario **después de toda la lista**, sin llevar el scroll/foco hasta él. La revisión independiente midió editor alrededor dey3558con scroll cercano109en viewportalto900. Cambiar una ayuda exige localizar el formulario al final de varios bloques. Reordenar usa operaciones Subir/Bajar de un puesto con guardado/recarga por acción.

**Propuesta:** edición junto a la fila seleccionada, o superficie de edición focalizada; llevar foco al editor y devolverlo al terminar. Lista compacta/edición por filas y ordenamiento eficiente con alternativa accesible de teclado, sin obligar a arrastre ni perder revisiones.

### P1 — En móvil, el catálogo desplaza el trabajo varias pantallas

La vista previa/editor de Llaves empieza aproximadamente eny2297en360×800y2175en390×844. Todo el catálogo queda antes de los campos; no hay desbordamiento horizontal, pero hace falta mucho desplazamiento para empezar. El problema crece con más categorías.

**Propuesta:** mostrar primero la categoría seleccionada y su ficha; ofrecer Cambiar categoría como buscador compacto/desplegable en celular, conservando selección y búsqueda. No convertir la adaptación responsive en apilar todo sin jerarquía operativa.

### P2 — Biblioteca y ficha contaminadas con datos de validación

El selector de biblioteca contiene49entradas,49valores diferentes, pero solo20etiquetas visibles distintas:9grupos de duplicados y29opciones adicionales indistinguibles por texto. Por ejemplo, varias entradas «Color · v1». Laptop muestra7campos llamados «Atributo ficticio histórico» entre los bloques útiles.

**Propuesta:** distinguir entradas por nombre, procedencia y código como detalle secundario, búsqueda y filtrado por compatibilidad; no presentar adaptadores ya agregados como opciones indistinguibles para volver a incorporarlos. Depurar/desactivar datos de prueba únicamente con autorización y conservación de historia. La contaminación es un problema de datos; no se soluciona borrando automáticamente ni suponiendo que todos los campos largos son errores de diseño.

### P2 — Validación, lenguaje y resultados vacíos interrumpen el flujo

- Los errores aparecen arriba de toda la administración, lejos del campo; no tienen asociación individual por aria-describedby/aria-invalid. Los controles sí tienen etiquetas.
- Una búsqueda sin resultados deja0categorías y ningún mensaje explicativo/estado.
- Un borrador de Llaves muestra «Marca y modelo no registrados», aunque esa ficha no tiene Marca/Modelo. Los términos «equipo», «activo» e identidad informática se mezclan.
- El entero Cantidad de copias muestra «Rango:1.0000a sin máximo»; formato innecesariamente técnico para contar llaves.
- Las distintas condiciones físicas/operativas escritas libremente generan opciones casi duplicadas en filtros; se requiere decidir sugerencias/reutilización sin convertir desconocidos en hechos confirmados.

**Propuesta:** validación cerca del campo y al momento apropiado, foco al primer error, lenguaje «activo» y resumen según ficha/datos conservados, números enteros sin decimales, estados vacíos accionables y sugerencias reutilizables de condiciones.

## Carga de trabajo y orden recomendado

1. Automatizar claves internas de categoría/campo/opción y acordar códigos patrimoniales sugeridos/manuales.
2. Acercar edición/errores/guardar al contexto; mejorar selección de categoría en celular.
3. Hacer biblioteca reconocible y tratar datos de prueba mediante el procedimiento separado autorizado.
4. Agilizar captura repetida con «Guardar y registrar otro» o duplicación controlada de datos comunes, sin copiar silenciosamente códigos, fotos, valores específicos o custodias. Esto es una propuesta, no funcionalidad implementada.

No quitar unicidad para disimular fricción. Separar identidad interna, código de catálogo y código físico del activo permite reducir carga sin perder trazabilidad. Las107pruebas funcionales previas comprueban comportamiento/integridad; no certifican por sí solas rapidez o comodidad de trabajo diario.

## Evidencia y límites

- Evaluación heurística independienteA:**22/40**, con fortalezas en conservación, borradores separados, preview compartida y selección visible; mayor debilidad en eficiencia/recuerdo/localización de controles.
- Recorrido principal en seis tamaños360×800,390×844,768×1024,1024×768,1440×900y1920×1080: sin overflow horizontal. Es medición de disposición, no prueba de cámara ni teléfono físico.
- EvaluaciónB:14muestras de7estados×2viewports, axe0reglas/0nodos con violaciones confirmadas en.category-admin. Ocho muestras tuvieron resultados incompletos de contraste,22ocurrencias de nodo; no afirmar contraste totalmente certificado. Detector de cuatro fuentes Razor:`[]`.
- Sin overlay inyectado, sin servidor local de visualización. Revisores usaron pestañas nuevas y las cerraron, sin escrituras. No equivalen a una auditoría completa de toda la aplicación.
- Evidencia privada externa:`C:\Users\jose1\AppData\Local\Temp\opencode\inventory-ux-review-20261201`, con capturas/resultados/create/add/edit/responsive/registration/final-changesyassessment-b-results. Perfil autenticado restringido al usuario local; no versionar cookies/perfil/capturas de datos.
- Revisiones de datos posteriores del titular pueden cambiar conteos; no se sustituyó el manifiesto histórico de limpieza por una selección automática nueva. El borrador UX y la categoría Llaves quedan identificados arriba.

Decisión pendiente para el próximo cambio de UX: ¿los activos ya tienen una etiqueta patrimonial que deba capturarse, o los nuevos deben recibir código generado automáticamente con opción manual? No se cambió esa regla durante este recorrido.
