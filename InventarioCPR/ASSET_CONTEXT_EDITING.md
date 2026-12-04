# Edición contextual desde el expediente

## Cómo usarla

En Inventario, abre el expediente del activo y busca **Asignación actual** en General, Control o Asignaciones. Los cambios se guardan y se reflejan en el mismo expediente.

| Acción | Qué cambia |
|---|---|
| Editar datos del responsable | La ficha de la persona en el catálogo, no su custodia. Puede afectar la información actual de otros activos relacionados. |
| Cambiar propietaria, usuaria o área | Solo el vínculo elegido en este activo. Las demás relaciones y la custodia permanecen. |
| Cambiar sede o ubicación física | Una nueva observación de ubicación para el activo. Se exige una ubicación activa perteneciente a la sede elegida. La oficina de una custodia compartida es independiente. |
| Transferir a otra persona | Cierra la custodia vigente y abre una nueva con una persona distinta. |
| Registrar devolución | Cierra la custodia, sin cambiar empresas o ubicación física. |

Los selectores reutilizan el editor de catálogo para crear o corregir entradas sin abandonar el expediente. El guardado explícito de catálogo es independiente y permanece si luego se cancela un cambio del activo. Al editar una ubicación existente desde el expediente, su sede de catálogo queda fija: el traslado se registra desde el selector del activo. La administración general de catálogos sigue disponible. Los cambios de clasificación sin diferencias se rechazan. Los movimientos compactos de custodia no registran inspecciones; la opción de inspección formal se mantiene en Asignaciones.

## Persistencia

Se reutilizan las operaciones de clasificación, custodia y catálogo. El movimiento de ubicación añade una fila a `equipment_location_observations` y una operación de auditoría, en la misma transacción, utilizando bloqueo del activo, revisión esperada, ID de observación esperado e idempotencia. Se retira únicamente la marca de ubicación pendiente/no aplicable, si existía, y se conserva en la auditoría previa. Cada traslado guarda los valores antes y después; las observaciones anteriores no se reescriben. El historial de ubicación presenta hasta 25 observaciones y recupera los nombres anteriores a correcciones auditadas del catálogo. La disponibilidad sigue derivando de la custodia abierta.

## Validación local

- Suite Release: **125 aprobadas, 0 fallidas, 10 remotas omitidas**. Seis casos nuevos cubren conservación de custodia, fotos y condición; nombres históricos; permisos; sede incorrecta, observación obsoleta, idempotencia y rollback al fallar auditoría; clasificación sin cambio y transferencia a la misma persona, incluida la vía de clasificación combinada.
- Dos recorridos completos de navegador con activos ocupados: Chromium escritorio y WebKit 26.0 en perfil móvil. Se corrigió el nombre del responsable, se canceló una edición, se cambiaron propietaria, usuaria y área, se registró sede/ubicación, se corrigió el nombre de una sede sin añadir traslado, y se transfirió a otra persona. Las comparaciones de persistencia verificaron que las fechas y valores anteriores de custodia se conservaron; no se cambiaron fotos ni inspecciones. El conjunto incluyó un activo con fotografía y otro sin ella.
- **72 comprobaciones de estado/resolución** en los seis tamaños de `AGENTS.md`: resumen, clasificación, advertencia de catálogo, ubicación, transferencia e historial. Sin violaciones Axe detectadas, desbordamientos según la medición ni errores JavaScript. Axe dejó 22 estados con contraste pendiente de evaluación automatizada. Se limitó la propagación del ancho interno de los selectores nativos en WebKit; el valor completo sigue visible debajo.
- En ambos motores se verificaron la recuperación tras bloquear la carga del módulo, la búsqueda y exclusión del responsable actual, la sede fija al corregir una ubicación, la integración en `/asignaciones` y la cancelación sin escrituras. Se aplicó Impeccable; la revisión independiente final aprobó el resultado después de las correcciones.
- Build Release sin advertencias ni errores, Publish Release correcto y EF sin cambios pendientes de modelo. No se generaron migraciones.

El entorno fue local, sobre PostgreSQL desechable y almacenamiento de fotos de prueba en memoria. WebKit 26.0 no equivale a una prueba con iPhone físico. No se modificó Neon, Cloudinary, Data Protection ni credenciales. Los cambios quedan sin commit ni push para revisar capturas. El trabajo anterior de tarjetas permanece en el árbol de trabajo.

## Capturas

- [Asignación actual, móvil](.impeccable/review/asset-context-webkit26-assignment-section.png)
- [Sede y ubicación, móvil 390×844](.impeccable/review/asset-context-mobile-location-editor-390x844.png)
- [Advertencia de catálogo, móvil 390×844](.impeccable/review/asset-context-mobile-catalog-warning-390x844.png)
- [Edición de empresa, escritorio 1440×900](.impeccable/review/asset-context-desktop-classification-editor-1440x900.png)

Las capturas se conservan localmente en `.impeccable/review/`. Los resultados de la sesión están en el directorio temporal `asset-context-20261204`; no publicar el estado de sesión privado.
