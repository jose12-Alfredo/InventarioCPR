# Inventario, categorías y series · 18 de diciembre de 2026

Implementación local sobre Blazor Interactive Server y .NET 10. Se usaron bases desechables de PostgreSQL 17.4, cuentas de prueba y datos ficticios. La verificación posterior en Neon se limitó a la rama de pruebas autorizada. La simulación y las capturas de referencia quedaron fuera del producto.

## Comportamiento y decisiones

- El selector compartido permite seleccionar una rama completa, buscar una hija incluso con la rama cerrada y desplegar sin seleccionar. Las cantidades de Inventario corresponden a la pestaña sin filtros y suman los activos directos y los de sus hijas una sola vez. El permiso de lectura vigente es para todo el inventario. La aplicación no tiene una separación adicional por empresa.
- Los filtros de características usan la ficha activa de la subcategoría o categoría sin hijos. El modelo actual no hereda automáticamente la ficha del padre. Los controles integrados y las referencias de biblioteca pueden compartir identidad. Las copias independientes conservan su identidad local. Se verifican también el tipo, la unidad, las opciones y la validez del valor en los nuevos límites.
- PostgreSQL busca los términos antes de paginar. El servidor recibe identificadores, motivos de coincidencia e indicadores de prioridad y filtros. Las celdas de la página se consultan en bloque. La custodia abierta determina responsable y disponibilidad. La búsqueda exacta por código o serie tiene prioridad. «Ver todas» mantiene la búsqueda y la pestaña.
- El número de serie conserva ceros iniciales. Los estados visibles son Registrado, Sin serie, Ilegible y Pendiente. Se avisa si otra ficha usa la misma serie o si el nombre de una característica indica una posible serie antigua. No se fusionan automáticamente los datos. El código interno conserva su unicidad.
- La galería usa claves verificadas por el servidor y dibujos locales. Respeta las elecciones manuales y conserva la prioridad de la foto del activo. Se mantiene el permiso de administración de categorías.
- Las preferencias de columnas se guardan en PostgreSQL por identificador de la cuenta de Identity, categoría y vista según el ancho disponible (escritorio, tablet o tarjetas). La vista de todas las categorías tiene su propia selección. Solo se muestran claves disponibles en la ficha vigente. Un cambio de etiqueta conserva la selección si se mantiene la clave. Se recuperan al abrir Inventario o cambiar de categoría o vista. Dos ventanas ya abiertas no se actualizan en tiempo real. Si se edita la misma selección desde dos equipos, prevalece el último guardado. Cuando aún no hay preferencias en la base, se importa la selección anterior del navegador para esa cuenta y vista, sin reemplazar registros existentes. Una cuenta de Consulta puede personalizar su vista sin adquirir permiso de edición de activos.

## Archivos de la aplicación

Rutas relativas a `InventarioCPR/`. La lista incluye archivos nuevos y modificados.

| Carpeta | Archivos |
| --- | --- |
| Application/Categories | CategoryIcons.cs, CategoryService.cs |
| Application/Inventory | InventoryColumnPreferences.cs, InventoryFields.cs, InventorySearch.cs, EquipmentInput.cs, InventoryService.cs, RegistrationService.cs, SpecificFieldWrites.cs |
| Application/Security | InventoryAccess.cs |
| Components/Categories | CategoryPicker.razor, CategoryPicker.razor.css |
| Components/Pages | Categories.razor, Categories.razor.css |
| Components/Shared | LucideIcons.cs |
| Components/Inventory | TechnicalFormPreview.razor, TechnicalFormPreview.Filters.cs, TechnicalFormPreview.razor.css, TechnicalFormPreview.razor.js, InventoryAssetCard.razor, InventoryAssetCard.razor.css |
| Components/Assignments | AssignmentAssetList.razor |
| Infrastructure/Persistence | InventoryDbContext.cs, Models/TechnicalConfiguration.cs, Models/InventoryColumnPreference.cs |
| Infrastructure/Persistence/Migrations | 20261218144610_SerialIllegible.cs, 20261218144610_SerialIllegible.Designer.cs, InventoryDbContextModelSnapshot.cs, SerialIllegible.review.sql, 20261218152251_InventoryColumnPreferences.cs, 20261218152251_InventoryColumnPreferences.Designer.cs, InventoryColumnPreferences.review.sql |
| ../InventarioCPR.Tests | AssignmentTests.cs, InventoryColumnPreferenceTests.cs, CategoryIntegrityTests.cs, InventoryAuthorizationTests.cs, InventorySearchTests.cs, SubcategoryTests.cs |

## Migraciones y publicación

[SQL revisable](Infrastructure/Persistence/Migrations/SerialIllegible.review.sql) y [migración EF](Infrastructure/Persistence/Migrations/20261218144610_SerialIllegible.cs). Solo se sustituye la restricción `CK_equipment_serial` para admitir `Illegible` con número nulo. Se conservan las columnas, los datos y los historiales. El script transaccional se ejecutó dos veces sobre una base local de prueba y se verificó el historial. Para revertir, la restricción anterior exige resolver primero cualquier fila con el nuevo estado. No hay conversión destructiva automática.

Después de la migración de serie, [SQL de preferencias](Infrastructure/Persistence/Migrations/InventoryColumnPreferences.review.sql) y [migración EF](Infrastructure/Persistence/Migrations/20261218152251_InventoryColumnPreferences.cs) crean la tabla `inventory_column_preferences`. Solo se guardan identificadores, tipo de vista y claves de columnas. La reversión de esta segunda migración eliminaría esas preferencias. Ambos scripts se probaron dos veces en PostgreSQL local.

La aplicación bloquea el arranque con migraciones pendientes. Antes de publicar, confirmar la versión y el historial de la base de destino, seguir la [rutina de actualización](PRODUCTION_SETUP.md) con las autorizaciones correspondientes, ejecutar primero el ensayo en pruebas y comprobar permisos de lectura, inserción y actualización de la tabla nueva. La consola de operaciones actualiza los permisos de aplicación. Confirmar cero migraciones pendientes antes de desplegar. La actualización de pruebas ya se completó según el detalle siguiente.

## Neon de pruebas · 18 de diciembre de 2026

Con autorización del usuario se verificaron TLS, el servidor, la rama `test-migracion-inicial` y la identificación interna Pruebas en PostgreSQL 18.7. La última migración aplicada antes de esta actualización era `OperationalReadiness`. Se aplicaron exactamente `20261218144610_SerialIllegible` y `20261218152251_InventoryColumnPreferences` mediante la rutina de actualización de la consola de operaciones.

- Se compararon 45 tablas y 1.703 filas previas sin diferencias. Se conservaron 82 definitivos, 13 borradores y 50 evidencias fotográficas. Cero migraciones pendientes en Inventario, Identity y protección de datos.
- Se confirmó que la conexión de la aplicación llega a la misma base. El servicio encontró por código un equipo de la última página y filtró por estado de serie. Se verificaron la inserción, actualización y lectura de preferencias y la inserción de un equipo con serie ilegible en una transacción que se revirtió. Se comprobó la ausencia de los datos temporales.
- Se ejecutaron 8 pruebas remotas adicionales, todas aprobadas, de esquema, integridad, fotos e Identity. Se omitieron las dos pruebas que guardarían activos permanentes en Neon. Las pruebas de navegador se hicieron en local.
- La publicación en Render queda a cargo del usuario. Para esta rama de pruebas no corresponde repetir las migraciones. La comprobación por comparación de filas no constituye un respaldo.

## Pruebas ejecutadas en local

- Compilación Release y `dotnet test InventarioCPR.Tests -c Release --no-restore` con las cuatro conexiones locales de prueba. Pasaron 197 de 207, sin fallos. Se omitieron 10 que requieren habilitar la rama remota de pruebas.
- La publicación local de Release con los parámetros de compilación del Dockerfile generó la aplicación, el módulo de Inventario y el recurso de arranque de Blazor. No se construyó ni desplegó la imagen remota.
- La suite local incluyó autorización, migración, conservación de series y borradores, finalización, asignaciones, conciliación, búsqueda fuera de la primera página, campos ocultos, tildes, orden de términos, series con ceros, coincidencias exactas, RAM y filtros por valor o mínimo. Se comprobó que «RAM 16» excluye resultados sustentados solo por el número de serie.
- En la simulación, «Ana 16 GB» devolvió 4 activos y «008XK92L3» devolvió 1. En el inventario local inicial había 54 definitivos, repartidos en 17 y 37. «Ana 16 GB» devolvió 2. Al cambiar de Laptops a Computadoras de escritorio se conservó RAM. Sillas la retiró con aviso y mantuvo la empresa y la consulta. «Ver todas» recuperó las dos coincidencias ocultas.
- En navegador se comprobaron la búsqueda rápida, las vistas con cero, una y varias filas, nombres largos, el teclado y el retorno de foco, las preferencias por usuario y vista, la cuenta de consulta, la alerta de duplicado y el selector de Asignaciones. Se crearon Limpieza y Plancha, se verificaron sus iconos tras recargar y se canceló una edición. Se guardaron y reabrieron borradores de ambos formularios y se comprobó una serie editada en la ficha.
- Chromium y WebKit en Windows, con interacción táctil emulada. Se revisaron 360×800, 390×844, 768×1024, 1024×768, 1366×768, 1440×900, 1920×1080 y 768×364. En las 16 combinaciones no se detectaron errores de página ni desbordamientos en los controles medidos. El encabezado mantuvo la alineación al inicio, a mitad y al final de la tabla. En Chromium se midieron 0 px de desalineación tras desplazar 280 px en horizontal. A 390 px se amplió el texto al 130 % sin desbordamiento de página. Axe no detectó infracciones en la zona de Inventario analizada en escritorio, celular y filtros dinámicos.
- Para la persistencia se probó la misma cuenta desde Chrome y WebKit con almacenamiento independiente. Se comprobó la recuperación de columnas generales y de RAM en Laptops, una selección distinta para tablet y el aislamiento de una cuenta de Consulta. Se comprobaron también la importación inicial, las preferencias vacías y la protección frente a una importación antigua concurrente.
- Las capturas se entregan por separado, fuera del repositorio, junto con los registros de la suite y las mediciones de navegador.

## Valores existentes en los filtros · 18 de diciembre de 2026

Pedido del usuario: poder escribir en los filtros, pero también ver los valores que ya existen para elegirlos con un clic, en todos los filtros.

- Los filtros de texto y número de la ficha (Marca, Modelo, Procesador, RAM y cualquier característica propia) muestran, al tocarlos, los valores registrados en la categoría elegida y sus subcategorías, con cuántos equipos tienen cada uno. Se puede seguir escribiendo: la lista se reduce sin distinguir mayúsculas ni acentos. Las fechas conservan su selector; los filtros de lista ya mostraban sus opciones.
- Los valores salen de las mismas celdas que usan los filtros, así que elegir uno siempre encuentra sus equipos. Se respeta la pestaña (definitivos o borradores). Las variantes que solo difieren en mayúsculas o espacios se muestran una vez, con la escritura más usada. Máximo 200 valores, los más frecuentes primero. Los números aceptan coma decimal.
- Campo combinado accesible (ARIA 1.2): flechas, Enter, Escape y Tab; clic o toque; se cierra al tocar fuera. Sin valores se avisa y se puede escribir igual.
- Archivos: `Application/Inventory/InventoryFilterValues.cs`, `Components/Inventory/FilterValueInput.razor` (+ `.css`, `.js`), `Components/Inventory/TechnicalFormPreview.Suggestions.cs` y las dos etiquetas del bloque de filtros en `TechnicalFormPreview.razor`. Sin migraciones ni cambios de reglas.
- Verificación local con datos ficticios: suite 210/0/10 con PostgreSQL local, prueba nueva `InventoryFilterValueTests`; Chromium y WebKit en 320, 360, 390, 768, 1024, 1440 y 1920 px: lista dentro de la pantalla, sin solapes ni desplazamiento horizontal, teclado, clic, toque y cierre correctos; Axe sin infracciones con la lista abierta; detector Impeccable sin hallazgos. Límite: emulación, no un teléfono físico; los filtros no se reducen según los demás filtros activos, solo por categoría.

## Límites y comprobaciones pendientes

- WebKit en Windows no cubre un iPhone o iPad físico. La ampliación de texto difiere del zoom nativo del navegador. Queda pendiente una revisión manual con lector de pantalla.
- No se usaron Render ni el almacenamiento externo de fotografías. Las pruebas de finalización, custodia y conciliación corresponden a la suite local, sin recorrido completo de esos procesos en navegador con servicios reales.
- La consulta utiliza `IS JSON OBJECT`, disponible desde PostgreSQL 16. Se probó en 17.4 y 18.7. Quedan por medir la duración y el consumo de memoria en volúmenes grandes con búsquedas amplias. Antes de una eventual publicación conviene confirmar la versión del servidor y revisar los posibles conflictos de series antiguas en un entorno autorizado.
