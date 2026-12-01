# Simplificación UX — validación real y publicación autorizada01/12/2026

## Resultado

**Migración20261201144321_SimplifiedInventoryExperience aplicada exclusivamente a test-migracion-inicial**, rama`br-flat-smoke-b4kdmosq`, endpoint`ep-raspy-dream-b476uukh`, neondb/TLSVerifyFull. Suite Release **114aprobadas,0fallidas,0omitidas**. Recorridos reales en Chrome visible con Neon y Cloudinary reales: **84comprobaciones estado/viewport**, Axe0/overflow0/pageErrors0.

No hubo nuevas funcionalidades en esta fase. No se cambió production, configuración Render, credenciales o Data Protection; no se eliminaron datos/fotografías. El usuario autorizó commit/push a main condicionado a estas comprobaciones; publicar código no autoriza otra migración/destino ni limpieza. La implementación y comparación local anterior están en `SIMPLIFIED_UX.md`.

## Destino, respaldo y migración

- Preflight: seis migraciones Inventory anteriores exactas y única pendiente autorizada. Identity/DP sin pendientes; modeloEF igual al snapshot. Tablas nuevas ausentes. SQL igual al generado por EF, alcance aditivo sin operaciones sobre Identity/DP o borrado de tablas/datos.
- SQL revisado: `Infrastructure/Persistence/Migrations/SimplifiedInventoryExperience.review.sql`. SHA-256 del **contenido UTF-8 ejecutado sin BOM**:`9D58233503C029776F96B96B5113538C4698ABB8D3CBCE2FC3E85C16E18C0F61`. El hash del archivo completo registrado en la fase local incluye su BOM y es`751111074308085BAD626A64E31646E1845B9E75E01C7B3ABC8975C42B13266D`; no son scripts distintos.
- Baseline anterior a la migración: **65activos,30fotos,13categorías**, con fixtures históricos y el borrador del recorrido UX anterior incluidos. No declararlos inventario empresarial confirmado.
- Backup lógico privado: **42tablas,1180filas,3secuencias**, DDL de los tres contextos. SHA-256:`5DF1674C6A7AA720A310ADD3303CADD29EC2F95340B7B7E9189658D16CF47EF0`.
- Recuperación en PostgreSQL17 loopback: datos/constraints/índices/triggers/secuencias verificados exactamente, normalizando NOTNULLdePG18/17 y UTC. El bootstrap del esquema crea7entradasSYSTEMde biblioteca: se sustituyeron por sus filas originales **solo en la copia local de recuperación**, para conservar IDs/timestamps. Los triggersUSERse suspendieron solo durante importación local y se rehabilitaron/verificaron. La copia se eliminó. No se tocaron triggers ni datos de Neon para recuperar. No equivale a PITR/roles/grants/copia física.
- Aplicación transaccional con locksSHARE de tablas anteriores, comprobación de ausencia de drift y límites de locks/sentencias. El primer proceso agotó su límite global antes de completar: la transacción no quedó aplicada, se comprobó historial antes de reintentar. La ejecución posterior terminó y se confirmó con un postflight independiente. **No volver a aplicar.**
- Resultado: **44tablas**,3triggers nuevos habilitados,64reservas iniciales que corresponden a códigos no provisionales;0pendientes. Todas las columnas/filas anteriores conservadas. Prefijos/counters/reservas no renumeran activos existentes. Migraciones anteriores y DataProtection permanecen intactos.

## Pruebas reales de integridad y concurrencia

1. Dos categorías ficticias generadas por nombre con el mismo prefijo`UX3FACFC0`.
2. Código manual`UX3FACFC0-00001` reservado; **ocho guardados automáticos concurrentes** en dos categorías obtuvieron códigos distintos, sin ocupar el manual.
3. Repetir cada solicitud con el mismo ID y contenido no creó otro borrador ni consumió otro código.
4. Carrera entre manual y automático por`UX3FACFC0-00010`: exactamente un propietario; en esta ejecución ganó automático y manual fue rechazado. No se dejaron códigos duplicados.
5. Borrador sin fotografía no pudo finalizar. Se conservaron sus datos e ID.
6. `dotnet test InventarioCPR.slnx -c Release` con cuatro opt-ins loopback y cuatro Neon autorizados: **114/0/0**, duración informada59s. Incluye siete tests de simplificación y las diez pruebas remotas que antes estaban omitidas. Carpeta de imágenes de toda la pasada:`inventariocpr-pruebas/usabilidad-20261201`.
7. La comparación final de las44tablas confirma que **ninguna fila anterior se perdió ni cambió**; se permite únicamente crecimiento monotónico de LastValue en contadores. Reservas previas permanentes preservadas. Identity, security y los historiales de migración coinciden exactamente. Se comprobaron así los códigos existentes comoEQ_1 y las relaciones/historia de empresas, áreas, fotos, técnica y custodias sin editarlas para la prueba.

## Recorridos de usabilidad con persistencia real

Se utilizó HTTPSlocal7475 para ejecutar el mismo código que se publicará, con **Neon/Cloudinary reales**, Chrome visible, formularios compartidos y actorIdentity existente verificado. Cookie controlada de transporte con DPefímero solo del host; no se cambió el llavero remoto, cuenta, contraseña, roles o securitystamp. No se afirma un login por contraseña en Render ni interacción física con cámara.

En escritorio1440×900y móvil390×844 se hizo desde la UI:

- Crear categoría por nombre, con código interno automático.
- Crear cinco características de texto/entero/decimal/selección/SíNo sin escribir claves; opciones por etiqueta yEnter.
- Editar una característica en diálogo enfocado; consultar su identificador antes/después y comprobar que **renombrar mantiene la misma clave**.
- Previsualizar; configurar prefijo opcional; duplicar solo por nombre, con cero activos al duplicar.
- Registrar y guardar borrador automático, código correcto al guardar, foto real subida a Cloudinary y finalización.
- Registrar manual con etiqueta ficticia; cerrar y recuperar **el mismo borrador/ID/código**; confirmar fotografía y finalizar.
- Consultar expedientes amplios, verificar valores capturados y ausencia de mensajes Marca/Modelo/RAM ajenos.

Por recorrido: **42clics,20entradas de texto,7selecciones y0identificadores técnicos escritos**. Las muestras de los7estados de cada recorrido se capturaron en360×800,390×844,768×1024,1024×768,1440×900y1920×1080: **84checks únicos**, sin sumar reintentos. Las fotografías son imágenes sintéticas claramente identificadas como pruebas; la integración/entrega/confirmación/hash sí son reales.

Impeccable: detector de cinco fuentesRazor`[]`; revisor independiente de capturas remotas: **ship**, sinP0/P1. DosP2no bloqueantes quedan como observaciones: reducir encabezados repetidos en preview móvil y cambiar la etiqueta «Código asignado al guardar» por «Código asignado» una vez guardado. No se desarrollaron refinamientos nuevos durante esta validación. Las garantías de foco/descarte/biblioteca/grupos/registrocompleto sin código previo ya se comprobaron localmente en la fase aprobada; no se suman esas62capturas a los84checks reales actuales.

## Conservación final y fixtures retenidos

**65→81activos,30→36fotos,13→19categorías**:16activos nuevos ficticios, de los cuales10son borradores de concurrencia y6definitivos con foto (4UI+2regresiones persistentes). Seis categorías nuevas:2deconcurrencia+2UI+2copias. No se crearon empresas nuevas; el único trabajador/sede/ubicación adicional proviene de la regresión persistente de técnica y queda identificado en el delta privado. No se conciliaron activos empresariales ni se borraron fixtures.

| Activo definitivo ficticio | ID | Código |
|---|---|---|
| UI escritorio automático |23c921c3-b926-487d-b0f2-91531a9c7132|U65708ED-00001|
| UI escritorio manual |f8a70e9e-8664-46c6-89cd-0cc910aedc80|U65708ED_PATRIMONIO|
| UI móvil automático |4ff8cb3a-317b-469c-892f-946e9b35ea37|U65708EM-00001|
| UI móvil manual |d606ae64-328e-49f7-8387-688c167d48b9|U65708EM_PATRIMONIO|
| Regresión persistente |02774a26-c7ee-42a6-b559-7f2a43f32155|PRUEBA_ebca21a3f128|
| Regresión de metadata |8011e2e3-19b8-43dc-95b9-741e0618a7fb|REG_SIMPLE_META_8011e2e319b8|

Los diez borradores de concurrencia tienen códigos`UX3FACFC0-00001`a`UX3FACFC0-00010`; IDs exactos en el manifiesto privado, no seleccionar por rango/prefijo para borrar. Prefijo de nombresUI:`VALIDA_UX_UI_9465708E`. Las copias no contienen activos. CategoríasUI:escritorio`4146e6bd-6404-43e9-a2f9-31ac8260cf19`,móvil`55c24ee1-14ec-45f0-8da0-7c0e41a35483`; categoríasconcurrencia`4f50d97f-032f-4adb-b6dd-e20da7ac094c`y`c9a71963-d22f-4271-a8e3-785a2d07956e`.

Fotos verificadas una por una mediante APIimage/authenticated, versión/carpeta correctas, descarga privada, SHA-256 y formato:

| PhotoEvidence.Id | Versión |
|---|---:|
|454c70ac-7e35-4ce4-9061-7506bac85311|1796147903|
|379852b6-2489-457c-84ce-87ea12b0f47d|1796147903|
|62eba39e-2851-4de2-b970-bf6ebf1abb12|1796148233|
|2e43638f-8325-405c-8f65-7edfe9ccb19b|1796148307|
|faa0a57c-5a37-4443-9bf1-5fd67945a0c6|1796148479|
|61ac8ce6-0d3a-4ba9-8253-acef394606da|1796148560|

Todos enAssetFolder`inventariocpr-pruebas/usabilidad-20261201`. Public_id exactos, equipo, hash y bytes en`fixture-manifest.json`externo; no contiene URLs firmadas ni credenciales. No se autoriza limpiar por carpeta ni liberar reservas/counters al retirar pruebas.

## Compatibilidad Render sin reconfiguración

- healthz204/acceso200/Blazor200 conTLS verificado.
- Un token antiforgery **obtenido de la instancia pública Render** se descifró usando ApplicationNameInventarioCPR, el llavero actual de la rama autorizada y C+A/B existentes, con generación de claves deshabilitada y conexiónDPde solo lectura. No se guardó el token ni se imprimieron secretos. Esto acredita compatibilidad del llavero servido; no equivale a exportar las variables del dashboard ni a afirmar cuál certificado se usa para futuras claves.
- Código de arranque/configuraciónruntime/DP/Cloudinary/Identity no cambió; cero variables nuevas obligatorias. Prefijo general incluido en appsettings con fallback; los prefijos por categoría están en la base migrada. Migraciones no se ejecutan al arrancar.
- Neon ya tiene el esquema exigido por el nuevo binario en el destino autorizado. ConfiguraciónCloudinarylocal existente se probó realmente con las6fotos; la configuración del servicio no se modificó. Contrato de configuración compatible, sin crear un servicio nuevo o efectuar deploy manual.
- Los datos de configuración privados no se exportaron/inspeccionaron en el dashboard; no se afirma lo contrario. Si Auto-Deploy está habilitado, el push puede usar la configuración existente.

## Evidencia y publicación

Build Release final:0errores/0advertencias. Publish Release:193archivos,Blazor/`form-ux.js`/SkiaLinux incluidos,sin certificados/keys/.env/secrets/configuraciónDevelopment. SHA-256 de ensamblado local:`F0B6D4CA61EC3E6181FE27F9D381C9FC01CD4F248C9CF26D724659562C7BC130`. Escaneo246archivosdetexto y comparación exacta contra8secretos locales:cero coincidencias reales;4avisos genéricos revisados eran placeholders/documentación/variable de código existentes. `git diff --check` correcto;arranque/Cloudinary/DP y migraciónConfigurableCategoryForms anterior sin diferencias. No se ejecutóDocker/Linuxdesdeesta máquina.

El host de validación7475 y PostgreSQL local55441 quedaron detenidos después de comprobar que no había bases inventariocpr_* restantes en el cluster local. Todos los fixtures y fotos remotos permanecen. No se solicitó contraseña por chat ni se modificó Environment/Auto-Deploy. La publicación se limita al commit/push autorizado; un autodeploy existente se comprueba sin cambiar su configuración.

Directorio privado externo:`C:\Users\jose1\AppData\Local\Temp\opencode\ux-neon-validation-20261201`, ACL restringida al usuario:

- preflight/backup/recovery/migration/postflight/concurrency/preservation/render-compatibility `.result.json`.
- `before.private.json`,`after-migration.private.json`,`final.private.json`:respaldos/snapshots privados, nuncaGit.
- `ui-state.json`,`fixture-manifest.json`,`concurrency-plan.json`,`concurrency.result.json`:IDs exactos de fixtures.
- `ux-neon-release.trx`:114/0/0;`desktop.result.json`,`mobile.result.json`:recorridos reales.
- Capturas/reportes ignorados `.impeccable/review/ux-neon-*`,84muestras. Ejemplos:`ux-neon-mobile-contextual-edit-390x844.png`,`ux-neon-desktop-option-editor-1440x900.png`,`ux-neon-mobile-auto-draft-390x844.png`.

Los Markdown distinguen esta fase real de la local anterior. AGENTS incorpora la regla permanente de recorridos reales para toda nueva funcionalidad, priorizando esfuerzo/campos/clics/desplazamiento/foco/validaciones, no solo tests/Axe. Los resultados de commit/SHA se confirman después de comprobar el remoto; los backups, cookies, capturas y material ajeno`design_referencias/`no se versionan.
