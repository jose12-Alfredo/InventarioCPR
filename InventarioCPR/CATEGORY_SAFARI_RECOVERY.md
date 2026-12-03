# Categorías: fallo de inicialización y recuperación — 03/12/2026

## Incidente y alcance de la evidencia

El usuario informa que Safari en su iPhone con iOS actual muestra el aviso global de Blazor «Ocurrió un error inesperado» al entrar a Categorías, tanto por URL directa como desde Inventario, y deja controles deshabilitados. Confirmó que sigue ocurriendo al reintentar y pidió corregir/publicar en GitHub.

**No se dispone de los logs privados de Render ni de una traza del iPhone físico.** El titular inició sesión normalmente en un navegador de diagnóstico, pero indicó que no tiene acceso al dashboard de Render. No se obtuvieron credenciales por chat, no se cambiaron cuentas/roles ni se habilitaron excepciones detalladas en producción. Por tanto, no afirmar que se inspeccionó una excepción real de ese iPhone o que su causa exacta quedó confirmada.

### Pruebas sobre Render publicado

- Chrome autenticado, viewport390×844: `/categorias` cargó21categorías, controles habilitados, sin alertas/error global. WebSocket `/_blazor` abierto, con mensajes en ambas direcciones.
- Motor **WebKit27.2** con viewport/tacto/user-agent de iPhone: URL directa y navegación desde Inventario, biblioteca, características, apertura/cancelación del editor sin guardar y vista previa correctas. El user-agent de emulación incluye campos históricos de iOS; no equivale al Safari instalado en el teléfono del usuario.
- No se modificó ningún catálogo, activo, imagen o configuración remotos. Todas las acciones de edición de diagnóstico se cancelaron sin guardar. La sesión local privada/cookies no se versionan.
- Con un **fallo de descarga inyectado exclusivamente en el navegador** para `/js/form-ux.q0xceuklnm.js`, se reprodujeron los síntomas:21categorías ya cargadas, siete botones deshabilitados y error global visible. La consola recibió: `There was an unhandled exception on the current circuit, so this circuit will be terminated.` No se alteró el archivo ni el servidor de Render.

Esto demuestra un defecto real y reproducible en la gestión del módulo JavaScript. **No demuestra qué causó el fallo original de descarga/interactividad en el iPhone**: para atribuirlo a red, caché, versión de Safari, respuesta del servidor u otra excepción aún haría falta la traza correlacionada del dispositivo/servidor.

## Defecto corregido

`Categories.OnAfterRenderAsync` importaba `form-ux.js` sin capturar excepciones. Un error de importación escapaba del ciclo de render, terminaba el circuito Interactive Server y dejaba `ready=false`. El mensaje de error global era la consecuencia, no la causa. Además, `FormSpecificationEditor` repetía la importación al primer render, incluso cuando no necesitaba enfocar una opción.

### Cambios

1. **Inicialización protegida:** separar datos cargados, módulo disponible y administrador listo. La inicialización espera los datos aunque el primer `OnAfterRender` ocurra durante su carga asíncrona; no depende de `firstRender` para habilitar controles.
2. **Recuperación real:** si falla la descarga, mostrar el error específico y **Reintentar carga**, manteniendo el circuito vivo. Los datos válidos ya cargados se conservan. Si falla la lectura inicial, reintentar solo esas consultas; nunca guardar, migrar ni restaurar datos automáticamente.
3. **Caché de módulos fallidos:** importar el asset resuelto por `Assets` y usar una URL de recuperación distinta después de un intento fallido. Algunos motores conservan el rechazo de una importación por URL; repetir exactamente la URL no garantiza otra descarga.
4. **Concurrencia y ciclo de vida:** guardias `initializing/retrying`, cancelación de llamadas JS al salir y liberación de la referencia al módulo. No reintentos automáticos infinitos ni operaciones simultáneas por doble toque.
5. **Editor:** quitar la importación redundante al primer render; enfocar la última opción con `ElementReference.FocusAsync`. Enter para añadir opciones sigue funcionando mediante el módulo cargado por la página.
6. **Diagnóstico:** evento de servidor **4101 / CategoryInitializationFailed**, con fase `data`, `module`, `editor` u `operation`, tipo de excepción y stack. No se registran mensajes arbitrarios de excepción, cookies, secretos, contenido del formulario o parámetros SQL. No se oculta ni deshabilita el error global de Blazor.

No se cambiaron reglas empresariales, servicios Application, esquema/migraciones, Identity/DP, almacenamiento de imágenes, credenciales ni configuración Render. El botón de recuperación reutiliza componentes/estilos existentes; Impeccable harden/craft y revisión independiente **ship**. Se conservan las reglas de diseño/responsive/usabilidad de `AGENTS.md`.

## Verificación de la corrección

Entorno local HTTPS7491, PostgreSQL loopback55441, cuenta ficticia local e imágenes de prueba en memoria. Sin conexión de aplicación a Neon/Cloudinary. Preparación local con migraciones existentes en base desechable; ninguna migración nueva.

**20checks navegador**, diez por WebKit y Chrome:

- Descarga bloqueada: error local y botón de recuperación, sin aviso global ni terminación del circuito.
- Fallo persistente: un segundo intento informa el fallo y permite otro; no bucle ni falsos controles habilitados.
- Restaurar la descarga y reintentar: petición real con nueva URL, controles habilitados **sin recargar la página**, error retirado tras éxito.
- Estado recuperado en **360×800,390×844,768×1024,1024×768,1440×900,1920×1080**: sin violaciones Axe detectadas, overflow horizontal ni errores JavaScript de página.
- Abrir editor, seleccionar lista, escribir opción y pulsar Enter: opción nueva enfocada; cancelar con confirmación sin guardar.
- Biblioteca y vista previa interactivas después de recuperar. Fallos de inicialización registrados como4101 en el log local; no excepción fatal del circuito durante las pruebas corregidas.

Suite segura Release: **112aprobadas /0fallidas /10remotas omitidas de122**. Build Release0errores/0advertencias. La prueba de fallo de red en navegador es una regresión funcional del mecanismo, no un test que simplemente comprueba la presencia de un mensaje.

Además, en WebKit móvil se creó **una categoría ficticia nueva exclusivamente local**, se guardó una característica de selección con dos opciones, se probó su preview y se reabrió tras recargar conservando su configuración. Los primeros ajustes de espera del guion no se cuentan como fallos de persistencia: se esperó al render interactivo real antes de escribir o volver a elegir categoría. El catálogo y Cambiar categoría también esperan ahora `ready`, evitando acciones prematuras durante prerender/recuperación.

Publish Release195archivos, bootBlazor/JS/SkiaLinux presentes, sin privados/Development/harness. Auditoría de257archivos candidatos del repo y195del paquete contra8secretos locales: cero coincidencias, valores no impresos y sin conexiones remotas de la auditoría. SHA256delensamblado `616D417EE42010FF110AA1D742379206BD96C69B7E00D23B66E90FBD2E01A41C`. Diffcheck correcto; reviewer independiente ship. HTTPS7491/PG55441 detenidos y cero bases locales `inventariocpr_*` restantes; evidencia retenida. Commit/push autorizados por el usuario; SHA definitivo se informa después de comprobar Git local/remoto. Sin deploy manual ni cambios de Render/Auto-Deploy.

### Evidencia

Directorio privado externo `C:\Users\jose1\AppData\Local\Temp\opencode\safari-categories-20261203`: `live.private.json`, `webkit-live.private.json`, `import-fault-before.result.json`, `recovery.result.json`, guiones y capturas. Logs locales en el harness `registration-layout-20261203/host.log`. Capturas locales ignoradas `.impeccable/review/categories-recovery-*`.

Los resultados privados de Render y sus cookies no se publican en Git. La publicación GitHub y un posible Auto-Deploy no certifican por sí mismos que el iPhone físico haya dejado de fallar. Si continúa tras actualizar el despliegue, correlacionar la hora del nuevo intento con el evento4101 y el log `Microsoft.AspNetCore.Components.Server.Circuits.CircuitHost`; no atribuir por defecto el fallo a Safari ni pedir cambios/borrado de datos.
