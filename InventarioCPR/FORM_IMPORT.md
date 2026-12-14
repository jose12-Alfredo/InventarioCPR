# Importar características desde otra categoría o subcategoría (Fase 1)

## Extensión actual local — Guardar en biblioteca

Ya se puede exportar una característica o varias desde la ficha hacia la biblioteca, conservando la configuración completa sin editar/vincular el origen ni copiar valores. Revisión de disponibles/equivalentes/conflictos y guardado atómico con las versiones existentes. El bloqueo de WebKit26 móvil también está corregido; RN-143, evidencia y capturas en `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`.191/0/10suite y matriz24estados Chromium/WebKit26/seis tamaños. **Sin commit/push hasta aprobación visual. Herencia no implementada.**

## Histórico — comprobación posterior al rediseño, anterior a la extensión

Pedido de tres principales con tres hijas cada una ejecutado localmente con Identity. Copia entre subcategorías, bloqueo de conflictos y vínculo/versiones de biblioteca comprobados en escritorio. **No existe herencia automática ni exportación de una característica de subcategoría a la biblioteca**; importar desde otra ficha no equivale a guardarla en Biblioteca. Se reprodujo además un bloqueo de selección en WebKit26 móvil, pendiente de diagnóstico. Evidencia y límites: `CATEGORY_REUSE_VALIDATION_20261214.md`. Esta comprobación no autoriza implementar Fase2 ni publicar en Render.

Propuesta de reutilización y herencia en dos fases aprobada por el usuario el 14/12/2026 («APRUEBO la propuesta…»). Autorizó **solo la Fase 1**, en local, y la **aprobó visualmente el 14/12/2026** («Sí, apruebo») tras revisar las capturas finales. Commit y push a `main` autorizados por el usuario el 14/12 («Sí, prepáralo»), solo con esta fase y separada del rediseño en curso; sin publicar en Render. No hay migraciones, no se tocó Neon, Render ni Cloudinary y no se cambiaron otras funcionalidades. La Fase 2 (herencia administrada desde la principal) está aprobada solo como concepto y espera la revisión de esta fase. Regla: RN-142 en `BUSINESS_RULES.md`.

## Qué ve el usuario

En Categorías › Características › **Agregar desde biblioteca** hay dos opciones:

- **Elementos guardados:** la biblioteca reutilizable de siempre, sin cambios.
- **Desde otra categoría o subcategoría:**
  1. Elegir el origen con el mismo selector jerárquico de Inventario y Registro. La ficha actual no aparece.
  2. Ver cada característica activa del origen con su tipo, los campos del grupo (si es repetible) y si es obligatoria, más su estado:
     - **Disponible**: se puede importar.
     - **Ya está en esta ficha**: la misma configuración ya existe. Si existe desactivada, se avisa que puede activarse desde Editar.
     - **Conflicto**: existe algo con el mismo nombre, el mismo bloque o el mismo elemento de biblioteca, pero con otra configuración. Se explica, no se puede elegir y no se reemplaza nada.
  3. Elegir algunas, o «Seleccionar todas las disponibles». El botón dice cuántas se importarán.
  4. Al importar, un mensaje confirma cuántas se agregaron y que el origen no cambió. Las copias se editan luego como cualquier característica.

Si se elige Modelo sin Marca, el aviso aparece junto al botón y la importación espera a que se agregue Marca. Si la ficha o el origen cambiaron mientras se elegía, no se agrega nada y se pide volver a cargar el origen.

## Reglas aplicadas

- **Se copia:** nombre, tipo, unidad, ayuda, obligatoriedad, opciones (también las desactivadas, para conservar el historial de opciones), mínimos, máximos, longitudes, grupos con sus campos y cantidades de filas, y bloques especializados (Marca, Modelo, Procesador, RAM, discos, etc.).
- **Orden:** el del origen, colocado después de lo que ya tiene la ficha. Marca se agrega antes que Modelo.
- **No se copian** valores de activos, borradores ni historial. Las características desactivadas del origen no se ofrecen; se indica cuántas son.
- **Vínculo con la biblioteca:** se conserva si la versión del origen sigue activa. Si no, la copia queda sin vínculo y se avisa.
- **Igualdad:** solo cuando toda la configuración coincide (tipo, unidad, ayuda, obligatoriedad, límites, opciones activas y campos del grupo). El nombre se compara sin tildes ni mayúsculas, pero nunca basta por sí solo.
- **Identificadores internos:** si el del origen ya existe en la ficha destino para otra característica, la copia recibe uno nuevo. Nunca se reutiliza ni se modifica el existente.
- **Destino:** no puede ser la misma ficha ni una principal que agrupa subcategorías.

## Servidor

- `Application/Categories/FormImport.cs`:
  - `ImportPreviewAsync(destino, origen)` lee ambas fichas en una transacción de lectura repetible y devuelve los estados.
  - `ImportAsync(solicitud, destino, revisión, origen, revisión del origen, claves)` trabaja en una sola transacción:
    1. Recibo idempotente.
    2. Bloqueo de la ficha destino y comprobación de las dos revisiones.
    3. Nueva clasificación en el servidor: solo se aceptan las «Disponible».
    4. Cada elemento pasa por las mismas validaciones que «Añadir característica»: límite de 100, un bloque por tipo, Modelo requiere Marca.
    5. Una revisión nueva de la ficha y una sola auditoría `FormImport` con origen y elementos agregados.
  - Cualquier error revierte todo.
- `BindAsync` (`FormLibraryService.cs`) se dividió en `BindAsync` + `BindCore`, con el mismo comportamiento. La importación reutiliza `BindCore`, así que no hay reglas duplicadas.
- Sin migraciones ni tablas nuevas.

## Verificación local, 14/12/2026

Hecha con datos ficticios en PostgreSQL local (127.0.0.1:55443), con el servidor de prueba local. No se probó contra Neon, Cloudinary ni Render.

- **Pruebas automáticas:** 3 nuevas en `InventarioCPR.Tests/FormImportTests.cs`:
  - Copia de campos, grupos, bloques y vínculo con la biblioteca; origen intacto; sin valores; la copia se edita sin afectar el origen.
  - Mismo nombre con otra configuración da conflicto, que bloquea la importación; claves que coinciden reciben una nueva.
  - Si algo falla no se agrega nada (Modelo sin Marca, límite de 100); solicitud repetida sin duplicar; revisiones viejas rechazadas; principal que agrupa rechazada.
- **Suite completa:** 187 aprobadas, 0 fallidas y 10 omitidas (solo remotas) de 197, repetida tras los últimos cambios. Antes de esta fase eran 184/0/10.
- **Navegador, recorridos reales en Chromium y WebKit 26** (perfil iPhone 13 con tacto), cada motor con su ficha destino:
  - Sillas → destino: Color en conflicto y no seleccionable. Material elegido con teclado (Espacio y Enter) en Chromium y con toque en WebKit; importado; el foco pasa al mensaje; el origen no cambió.
  - «Ficha técnica y grupos»: «Seleccionar todas» importa 4 elementos (grupo con 2 campos, Procesador, RAM, discos). Todas pasan a «Ya está en esta ficha» y el origen no cambió.
  - Monitores: con Modelo sin Marca aparece el aviso y el botón se bloquea; con Marca se importan 3.
  - Editar la copia («Material» → «Material del tapiz») no cambia Sillas.
  - Cambio simultáneo desde otra pestaña: aviso «Esta ficha cambió…» y ninguna característica agregada.
  - Ningún valor de activo copiado.
- **Medición por elemento** en 360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080: contenido recortado, elementos que salen de su contenedor o de la pantalla, elipsis, objetivos menores de 44 px, textos encimados, Axe y desborde de página. Datos normales con la versión final: 60 mediciones (cinco vistas × seis tamaños × dos motores) con 0 problemas, Axe sin infracciones y 0 errores de página; Chromium 6 recorridos y 30 mediciones, WebKit 26 6 recorridos y 30 mediciones. Datos extremos (nombres de 100 caracteres sin espacios, características y ayudas largas, origen vacío con ruta larga): Chromium 36 mediciones y 6 recorridos con 0 problemas; WebKit 26 lo mismo después de corregir el ancho de la columna (ver abajo). La medición de Chromium con datos extremos se hizo antes de ese último ajuste de CSS, que solo limita el ancho de la columna.
- **Corregido durante la prueba:**
  - En WebKit 26, a 1024×768, el panel del selector se abría hacia arriba sin limitar su altura y su parte superior salía de la pantalla. Ahora, si no cabe, se ajusta al espacio disponible (`CategoryPicker.razor.js`).
  - Los recorridos del selector en Inventario, Asignaciones y Registro se repitieron en ambos motores después de este cambio: 21 recorridos y 84 mediciones con 0 problemas, con los datos originales de esa prueba (Chromium 11 recorridos y 42 mediciones; WebKit 26 10 recorridos, porque la prueba de teclado físico solo corre en escritorio, y 42 mediciones).
  - En WebKit 26, con un origen de nombre extremo sin espacios, el selector de origen se ensanchaba y empujaba el panel fuera de la pantalla en los seis tamaños. Se corrigió limitando la columna del panel (`minmax(0,1fr)`); ahora el nombre envuelve completo.
  - En celular, las dos opciones ahora se apilan para que cada texto quepa en una línea.
  - Tras importar, el foco pasa al mensaje de resultado.
  - Tamaños de letra ajustados a la escala de `DESIGN.md`.
- **Impeccable:**
  - El detector no encontró problemas nuevos. Queda un aviso previo de tamaño de letra (1.25rem), que no es de esta fase.
  - Revisión visual de las capturas en computadora, tablet y celular.
- **Capturas locales** (ignoradas por Git): `.impeccable/review/import-*` y finales `final-importar-{computadora,tablet,celular}.png`.
- **Límites:** WebKit 26 con perfil de iPhone es emulación, no un iPhone físico. Teclado virtual y lectores de pantalla reales sin probar.
