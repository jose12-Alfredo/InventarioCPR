# Guardar en biblioteca y corrección WebKit 26 — 14/12/2026

**Implementado y verificado en local. Publicación en GitHub autorizada el14/12/2026 por el usuario («subilo»), después de la entrega de resultados y capturas.** Esta autorización supera las referencias de espera de aprobación al final del informe, que describen el cierre previo. No se inició la Fase 2 de herencia, no se añadieron migraciones y no se accedió a Render ni a servicios remotos.

## 1. Causa reproducida del bloqueo móvil

En el diseño de `3749b7a`, `#cat-tree-menu` (`popover="auto"`, cerrado) estaba dentro de `.cat-tree`. En tablet/celular, seleccionar una subcategoría quita `is-choosing` al contenedor y el árbol vuelve a `display:none`. **Ocultar ese ancestro del popover nativo bloqueaba WebKit26**, aun sin abrir previamente el menú.

Prueba con el mismo motor26.0, datos y sesión Identity local:

1. Antes: abrir el catálogo, buscar Cámaras, seleccionarla. Consola: WebSocket conectado; evento de selección recibido; mutación del DOM con título Cámaras y árbol cerrado. Después no se ejecutaba el temporizador de comprobación y el navegador no respondía a consultas/captura. No hubo excepción correspondiente en el servidor.
2. Mantener el árbol visible evitaba el bloqueo, pero **no se adoptó** porque perdería el comportamiento móvil.
3. Desactivar solo `reveal`, anclas CSS, scroll, Grid, contenedor o sticky no lo resolvía. Retirar el popover o el menú del árbol sí lo evitaba, pero **no se eliminó ninguna acción**.
4. Mover solamente el panel del popover fuera del árbol lo resolvió manteniendo el resto de la página. Esa es la corrección de `Categories.razor`: mismo botón, panel nativo, acciones, anclaje y cierre al elegir.
5. Regresión controlada sobre el binario corregido: volver a colocar el panel dentro del árbol en el DOM del navegador reproduce el bloqueo; sin esa alteración funciona. `diagnosis-regression.json` frente a `diagnosis-baseline.json`.

La reproducción se hizo después de comprobar `cprStartup.started`, con sesión validada y WebSocket conectado. El error incidental de `/_session` anotado en la primera investigación no es necesario para reproducir este bloqueo. No se cambiaron sesión, transporte, red ni configuración para corregirlo. La causa aquí identificada es la interacción DOM/render de WebKit26 con el popover y su ancestro colapsable; no se afirma haber inspeccionado una pila nativa interna del motor ni un iPhone físico.

## 2. Uso de «Guardar en biblioteca»

En **Categorías → Características**:

- Cada característica tiene la acción contextual **Guardar en biblioteca**.
- Para varias, pulsar **Seleccionar para biblioteca**, marcar algunas o todas y pulsar **Guardar en biblioteca (n)**.
- Se abre una revisión con origen y configuración. Cada elemento indica **Disponible**, **Ya existe en biblioteca** o **Conflicto**. Se pueden desmarcar disponibles antes de confirmar.
- **Ver configuración** muestra nombre/tipo, unidad, ayuda, obligatoriedad, actividad, límites, opciones disponibles/retiradas y estructura de grupos con sus campos. Los bloques especializados conservan su clase y configuración.
- El botón **Guardar n características** actúa solo sobre las disponibles elegidas. Las equivalentes no se duplican; las que comparten nombre con otra configuración no se sobrescriben. Si todo ya existe o está en conflicto, Guardar queda deshabilitado.
- El origen **no se modifica, elimina ni vincula automáticamente a la nueva entrada**. Se crea un elemento independiente de biblioteca, versión1. No se copian valores, activos, borradores, fotografías o custodias.
- Agregarlo después a otra ficha sigue usando la biblioteca existente. La nueva ficha puede editar su copia; guardar otra versión de biblioteca no actualiza las fichas automáticamente. **Revisar actualización** mantiene la confirmación explícita existente.

La revisión es un diálogo nativo con un solo cuerpo desplazable y acciones accesibles. Cancelar/Escape devuelve el foco al botón que abrió el diálogo; al guardar pasa al resultado. En WebKit táctil se recuerda explícitamente el botón tocado, ya que un toque no lo convierte necesariamente en `document.activeElement`. `rememberEditorFocus` admite ese elemento opcional; las llamadas existentes sin argumento conservan su comportamiento.

Los errores quedan junto a las acciones con foco. **Revisar de nuevo** actualiza las equivalencias y la revisión de origen. Se descartan respuestas antiguas si el usuario cierra y vuelve a abrir durante una consulta.

## 3. Servidor e integridad

- `Application/Categories/LibraryExport.cs`: vista previa y `ExportToLibraryAsync`, con permisos del actor Identity, revisión de categoría, recibo idempotente y auditoría `LibraryExport`.
- Reutiliza `ToSpec` y el escritor `SaveLibraryCore`, extraído del guardado de biblioteca existente. No hay un segundo almacenamiento ni otro sistema de versiones.
- Compara contra la última versión de cada identidad, incluso si no está disponible. La equivalencia compara la configuración completa, incluyendo opciones y campos de grupo inactivos. Los nombres ignoran tildes/mayúsculas; las claves internas y la posición de la raíz dentro de la categoría no identifican una nueva característica.
- Bloquea la ficha durante la exportación y utiliza el mismo bloqueo global de biblioteca que su editor. Vuelve a clasificar al guardar, evita duplicados simultáneos y dentro del propio lote. Si aparece un conflicto, falla el lote completo, sin guardado parcial.
- Guardar de nuevo la misma solicitud no crea otra identidad ni otra versión. Una solicitud reutilizada con otro contenido se rechaza.
- No se escribe en definiciones, revisiones o valores de activos de origen. El evento auditado registra la operación de exportación y los IDs de biblioteca creados.

Regla confirmada: RN-143 en `BUSINESS_RULES.md`. RN-142 (ficha→ficha) y RN-130 (principales que solo agrupan) se conservan. **No hay herencia.**

## 4. Validación ejecutada

Entorno: HTTPS local7498, Identity ficticio, PostgreSQL loopback55443, base de pruebas separada. Se conservaron las tres principales y nueve subcategorías de la prueba anterior. Las nuevas características y entradas de biblioteca son ficticias y permanecen en esa base local.

| Verificación | Resultado |
|---|---|
| Suite Release con cuatro opt-ins locales y todos los remotos desactivados | **191 aprobadas,0 fallidas,10 remotas omitidas** de201 |
| Pruebas nuevas `LibraryExportTests` |4: ocho tipos simples, grupos/campos inactivos, siete bloques especializados, configuración íntegra, valores de activo no exportados, origen intacto, versiones, conflictos, atomicidad, repetición, permisos, revisión antigua y concurrencia |
| Regresión dirigida sobre la versión final |35/35: exportación, compatibilidad de render de diálogos, CategoryPicker y separación de entornos |
| Recorrido completo Chromium escritorio y WebKit26 táctil |Crear en subcategoría → guardar individual → seleccionar/guardar varias → agregar en otra subcategoría → editar copia sin cambiar origen → publicar versión2 → comprobar que no se aplica sola → revisar/aplicar solo al destino → conflicto sin sobrescritura. Correcto en ambos |
| Matriz de versión final |**24 estados/viewport**: selección de características y diálogo × seis resoluciones × dos motores.0 incidencias de límites internos/recortes/solapamientos medidos,0 overflow de página y0 violaciones Axe detectadas en esas superficies |
| Selección móvil y menú del árbol |Abrir/cerrar árbol, Contraer/Expandir todas y volver a seleccionar sin bloqueo, en las cuatro vistas estrechas de ambos motores; escritorio mantiene el árbol. El menú sigue funcionando |
| Recuperación adicional |Ambos motores: abrir configuración, Escape con retorno al botón, cambio real de origen desde otra pestaña, rechazo sin escritura parcial, error visible/enfocado, revisar y reintentar con una sola entrada, foco en el éxito.0 errores de página |
| Build Release |0 errores,0 advertencias |
| Impeccable |Contexto, PRODUCT/DESIGN/brief, Craft floor/Harden/Polish, revisión visual de estados y fuente; detector final `[]` |

Seis resoluciones: **360×800,390×844,768×1024,1024×768,1440×900,1920×1080**. Longitudes habituales y una característica de más de120 caracteres sin espacios, grupos, bloque especializado, disponibilidad/equivalencia/conflicto. Se midieron hijos y fragmentos de texto; se excluyeron solo contenido `sr-only`, detalles cerrados y la parte deliberadamente desplazada del cuerpo del diálogo. Se esperó a terminar las transiciones existentes del sistema antes de medir contraste; no se modificaron animaciones globales.

La matriz completa R2 generó24 estados y la matriz final repitió esos24 después del acabado de foco/recuperación; **no se suman como48 casos únicos**. Las ejecuciones R1 y diagnósticos fallidos se conservan como historial y no se cuentan como validación final. El panel exterior no desplaza: `overflow:visible`, cabecera/pie no encogibles y scroll únicamente en el cuerpo; sin usar recorte para esconder textos.

Límites: emulación Playwright en Windows, no iPhone/iPad físicos, teclado virtual o lector de pantalla real. Axe y mediciones no prueban por sí solos accesibilidad total. No se validó contra servicios remotos.

## 5. Capturas y procedencia

Capturas reales sin retoque, píxeles CSS, ignoradas por Git:

- **Computadora1440×900:** [selección lista para guardar · Chromium](.impeccable/review/library-export-chromium-1440x900.png) · [estado final revisado](.impeccable/review/library-export-chromium-1440x900-final-state.png).
- **Tablet768×1024:** [selección lista para guardar · WebKit26](.impeccable/review/library-export-webkit26-768x1024.png) · [estado final revisado](.impeccable/review/library-export-webkit26-768x1024-final-state.png).
- **Celular390×844:** [selección lista para guardar · WebKit26](.impeccable/review/library-export-webkit26-390x844.png) · [estado final revisado](.impeccable/review/library-export-webkit26-390x844-final-state.png).
- [Conflicto · WebKit26](.impeccable/review/library-export-webkit26-conflict.png) · [Error por edición simultánea · WebKit26](.impeccable/review/library-export-webkit26-stale.png).

«Estado final revisado» vuelve a mostrar los mismos elementos después de haberlos guardado y actualizado: por eso contiene equivalencias/conflictos y el guardado deshabilitado. No es una operación pendiente ni una captura simulada.

Guiones/resultados externos en `C:\Users\jose1\AppData\Local\Temp\opencode\category-proof-20261214`: `diagnose.cjs`, `diagnosis-regression.json`, `diagnosis-baseline.json`, `export-e2e.cjs`, `export-e2e-R2.result.json`, `export-e2e-R2-final-matrix.result.json`, `export-recovery.cjs`, `export-recovery.result.json`. `proof-auth.private.json` es privado y no debe incluirse en la entrega ni en Git.

La aprobación del diseño anterior no autoriza publicar esta fase. **Esperar aprobación visual antes de commit/push.**

Cierre: comprobación final de PostgreSQL con12categorías y0activos en la base local conservada; anfitrión7498 y PostgreSQL55443 detenidos. `git diff --check` correcto, índice sin cambios preparados. Los archivos privados y las capturas siguen fuera de Git; `design_referencias/` conservado sin tocar.
