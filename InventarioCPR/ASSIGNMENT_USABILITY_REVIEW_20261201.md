# Recorrido real de asignación desde cero —01/12/2026

**Resolución local posterior aprobada:** el titular autorizó organización opcional, inspección opcional, creación contextual y operación única. Implementación/recorridos/comparación en `CONTEXTUAL_ASSIGNMENTS.md`, migración20261201210110preparada sin aplicar a Neon ni publicar. Los errores y dependencias obligatorias documentados aquí corresponden al diagnóstico del sistema publicado anterior, no a las reglas nuevas.

## Pedido y resultado

El titular pidió probar en el navegador, no solo explicar el código: crear un equipo, crear su empresa, crear un responsable y asignárselo para comprobar las dificultades del flujo. Se utilizó **Chrome visible y el sistema publicado**, con login normal realizado por el titular. Todas las altas/asignaciones se guardaron mediante formularios de la UI. No se usó SQL ni se modificaron módulos/configuración/credenciales/migraciones.

**Recorrido completado y reabierto correctamente:** equipo `EQ-00007`, empresa y responsable nuevos, disponibilidad **Ocupado** y custodia reflejada en el expediente amplio. Foto sintética identificada como prueba subida/confirmada; no evidencia de un equipo físico de la empresa. Observaciones y condiciones señalan expresamente que la entrega/inspección son simuladas para evaluar UX. No se alteraron activos existentes.

## Datos ficticios creados y conservados

Prefijo visible de nombres **PRUEBA_ASIG_UX_9EF83F1C**. No seleccionar por este prefijo para limpiar sin un manifiesto/autorización posterior.

| Registro | Identificación |
|---|---|
| Laptop ficticia de recorrido | Código EQ-00007; ID198e4417-cfae-4bf3-83de-ffff9b3438b9 |
| Empresa ficticia | ID19e68b74-31b7-41f0-915e-85a116908149; elegida como propietaria y usuaria |
| Departamento de prueba | PRUEBA_ASIG_UX_9EF83F1C · Departamento de prueba |
| Área de prueba | IDfd9846e8-3a26-4ca7-8f86-7cd6209ded27; vinculada al departamento nuevo |
| Responsable de prueba | ID45b50414-3ca2-4e33-bdfa-e49bc41d6b86; activo, habilitado y con el área nueva |
| Persona que comprobó — prueba | IDacd60502-e3ce-41be-a11c-82f71719813b; creada en Trabajadores, sin habilitación de recepción y sin área |

La persona que comprobó **no necesita ser distinta del custodio**. Se creó otra en esta prueba para ejercer también la falta de alta contextual del selector de inspección. No se crearon cuentas Identity ni contraseñas. El área administrativa del activo es opcional; se completó con la misma área nueva, sin confundir esa elección con el requisito que actualmente exige el servidor para habilitar al responsable.

Una custodia nueva y su inspección/auditoría quedaron asociadas al fixture. No se transfirió, devolvió o borró después: la pantalla final permanece con el responsable asignado y Ocupado.

## Lo que se hizo realmente

1. Abrir Registro rápido y crear Laptop de prueba con código automático. El alta no permite elegir empresa/responsable ni crearlos desde allí.
2. Guardar borrador, subir imagen sintética, confirmar principal y finalizar. Reabrir y obtener el mismo ID/código.
3. Ir a Asignaciones del fixture. Abrir clasificación; comprobar que los selectores de empresa/área no tienen alta contextual.
4. Pulsar Asignar, buscar al responsable que todavía no existe: el selector queda únicamente con «Seleccione un trabajador», sin Crear responsable.
5. Cambiar a Empresas, personal y áreas; elegir Empresas, Nueva entrada, escribir nombre y guardar.
6. Volver a Operaciones e historial; seleccionar **la misma empresa dos veces** (propietaria/usuaria) y Guardar clasificación, separado de la asignación.
7. Intentar crear trabajador sin área: error real **«Para recibir equipos el trabajador necesita área.»**
8. Ir a Áreas, intentar guardar sin departamento: error real **«Seleccione el departamento del área.»**
9. Cambiar a Departamentos, crear uno; volver a Áreas, volver a escribir el nombre, elegir departamento y guardar.
10. Volver a Trabajadores, volver a escribir responsable, elegir área y guardar. Crear también la persona de comprobación; desmarcar Habilitar para recibir equipos para poder guardarla sin área.
11. Volver a la operación del mismo equipo, completar área administrativa elegida y guardar clasificación. Abrir de nuevo Asignar, elegir responsable, elegir inspector, introducir condiciones simuladas y nota, confirmar operación.
12. Recargar Asignaciones y verificar empresa/responsable/área/Ocupado. Volver al inventario y abrir expediente, comprobar custodia en la sección Asignaciones y carga de foto. Regresar a la pantalla de asignación ya guardada.

Se registraron **43clics,14entradas de texto y16selecciones** en las acciones instrumentadas del recorrido. Incluyen intentos deliberadamente inválidos y reintentos del guion por esperas de render; algunas acciones de navegación/archivo/nota no están en ese contador. **No son el mínimo de acciones necesarias ni una medición limpia para comparar rendimiento antes/después.** La evidencia fuerte es la secuencia de dependencias y los cambios de contexto, reproducidos en formularios reales.

## Fricciones comprobadas

### 1. Crear algo que falta obliga a abandonar la asignación

Empresa, área, responsable e inspector solo ofrecen selección; no alta/edición allí mismo. El usuario debe descubrir un módulo de catálogos, cambiar de tipo y regresar a la operación. La búsqueda sin resultados de trabajadores no ofrece recuperación accionable.

**Prioridad:** Crear/Editar junto al selector, diálogo breve con contexto conservado y nueva entrada seleccionada al guardar; mantener búsqueda/selección sin crear duplicados de personas.

### 2. La jerarquía organizativa bloquea la primera entrega

Para habilitar un responsable nuevo hoy hace falta área activa; para crear esa área, departamento activo. La pantalla de asignación no anticipa esta dependencia. Cambiar de catálogo reinicia el formulario, por lo que se vuelve a escribir al trabajador al regresar.

**Prioridad:** resolver las altas necesarias en el contexto, sin perder lo escrito. Revisar con el titular qué jerarquía organizativa es realmente obligatoria antes de cambiar la regla; no inventar áreas/departamentos genéricos ni modificarla silenciosamente para hacer pasar el recorrido.

### 3. Propietaria y usuaria se presentan siempre como dos tareas

Se eligió exactamente la misma empresa en dos selectores. La distinción de propiedad/uso es válida cuando difieren, pero no ayuda pedir ambas como elecciones independientes sin una alternativa simple.

**Prioridad:** una elección explícita «La misma empresa es propietaria y usuaria», mostrando otro selector solo si el usuario indica diferencia. No sobreescribir registros existentes que ya sean distintos ni inferir transmisiones legales.

### 4. Clasificación y custodia tienen guardados diferentes

Se puede guardar empresa pero continuar sin responsable, o tener que guardar de nuevo al completar área. Hay que saber que Guardar clasificación no equivale a Confirmar operación.

**Prioridad:** un flujo guiado de Empresa → Responsable → Entrega con resumen claro, guardado coordinado/idempotente y posibilidad explícita de mantener sin asignar. Conservar la semántica y auditoría de cada hecho; no ocultar un guardado parcial.

### 5. La persona que comprobó también debe descubrirse en Trabajadores

No hay un botón para crearla en el selector de inspección. El catálogo no explica al entrar que es también el lugar de inspectores. Nueva entrada de Trabajadores activa por defecto la recepción de equipos; para crear solo un inspector sin área hay que desmarcarla.

**Prioridad:** «Personas y responsables» con propósito comprensible; alta contextual de quien comprobó. Permitir elegir al mismo responsable si realmente inspeccionó, pero nunca asignarlo automáticamente ni inventar una comprobación física.

### 6. Texto genérico y datos de prueba dificultan orientarse

«Nueva entrada», «Catálogo» y «Guardar catálogo» no dicen Crear empresa/Guardar trabajador. Las listas contienen fixtures e identificadores abreviados. Para quien quiere asignar un equipo, la interfaz habla más de estructuras del sistema que de completar la entrega.

**Prioridad:** acciones específicas por entidad, ayuda breve donde hace falta y tratamiento de pruebas por un procedimiento separado autorizado. No borrar registros/historia para reducir visualmente la lista.

## Evidencia y límites

Evidencia privada externa (ACL restringida):

`C:\Users\jose1\AppData\Local\Temp\opencode\assignment-ux-review-20261201`

`state.json` contiene las acciones, nombres/IDs de los fixtures y confirmaciones `assigned`, `verifiedAfterReload`, `detailVerified`. Capturas: `classification-no-inline-create.png`, `responsible-missing-no-create.png`, `worker-blocked-needs-area.png`, `area-blocked-needs-department.png`, `company-created.png`, `responsible-created.png`, `ready-to-assign.png`, `assignment-summary-confirmed.png` y `expediente-assignment-verified.png`.

Los primeros clics del guion que esperaban un cambio antes de que Blazor terminara de renderizar no se presentan como fallos de guardado de la aplicación. Se retomó el mismo fixture sin duplicar activo, empresa o personas. Se validó persistencia después de recargar y en expediente, no únicamente un mensaje de éxito.

Esta fase es **un diagnóstico de uso y datos de prueba solicitados**, no la implementación de las mejoras propuestas, una auditoría completa móvil/Axe ni una certificación de entrega física. No hubo commits, push, despliegue, migraciones, cambio de credenciales/roles/configuración o eliminación. Chrome se dejó abierto en la asignación guardada para que el titular la vea.
