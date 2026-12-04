# Categorías: fallo de inicialización y recuperación — 03/12/2026

## Causa reproducida con WebKit26.0 — error al aplicar batch2, 04/12/2026

El usuario aportó el log de ChromeiPhone: aviso de LongPolling, seguido de **`There was an error applying batch 2`**, excepción fatal del circuito y desconexión. El número2 es el primer lote de renderizado de Blazor Server, no prueba que la descarga del módulo haya fallado. Se dejó de tratar ese aviso de transporte como la causa.

### Defecto preciso

`<dialog ... @oncancel="CancelElement" @oncancel:preventDefault>` en Categorías parecía una directiva de Razor válida, pero el código generado realmente contenía:

```csharp
__builder.AddAttribute(426, "@oncancel:preventDefault");
```

El modificador de ese evento **no se transformaba en una instrucción de Blazor**: llegaba literalmente a `Element.setAttribute`. El mismo defecto estaba en `ContextDirectoryEditor`. WebKit26.0 rechaza nativamente ese nombre con:

```text
InvalidCharacterError: Invalid qualified name: '@oncancel:preventDefault'
```

Chrome y WebKit27.2 aceptaban el nombre, por lo que las primeras pruebas no detectaron la incompatibilidad. Se instaló y ejecutó **WebKit26.0 real de Playwright1.55/build2203**; no se usó solo un user-agent de iPhone ni una excepción inyectada.

### Reproducción antes/después

- Host local7492 con el ensamblado publicado anterior, PostgreSQL/Identity ficticios locales: en WebKit26.0, `setAttribute` lanza el error nativo exacto, aparece **error applying batch2**, aviso global, Cargando y controles deshabilitados. Un wrapper de observación registró la llamada y relanzó la excepción original; no fabricó el fallo.
- Host7491 con la corrección, mismo motor: Categorías carga sin atributo inválido, error global ni errores de página en360×800,390×844,768×1024,1024×768,1440×900,1920×1080.
- Escape de editor abierto con teclado: rechazar descarte conserva texto/ventana; aceptarlo cierra y restaura foco. El editor contextual de empresas también conserva su guardia de descarte.
- Categoría ficticia local nueva con lista/dos opciones guardada y recuperada tras recargar; Enter añade/enfoca opción. Borrador/foto sintética/finalización y arranque de Asignaciones correctos con WebKit26.0.
- **Dos regresiones sobre el árbol de render compilado** fallaron con el binario anterior por ese atributo y pasaron con el corregido. Escaneo de código Razor generado final: ningún `AddAttribute` literal cuyo nombre empiece por`@`.
- Suite segura Release: **119aprobadas/0fallidas/10remotasomitidas de129**. Build0errores/advertencias. Revisión independiente final **ship**.

### Corrección mínima

Se quitaron los dos modificadores no soportados. `showEditor` instala una sola vez un listener nativo `cancel` que llama a `preventDefault()` sincrónicamente; el `@oncancel` válido sigue llamando al controlador C# para confirmar descarte y cerrar cuando corresponde. No se cambió el diseño, permisos, guardados, datos o reglas de negocio.

**Se retiró la ruta forzada LongPolling para iOS**, que no solucionaba este defecto del DOM: todos los dispositivos vuelven a la negociación/fallback soportados por SignalR. La comprobación de sesión y sus protecciones de recuperación permanecen. En el código oficial de Blazor el aviso observado se emite al usar LongPolling, incluso cuando se eligió explícitamente; no basta para diagnosticar VPN/proxy o fallo WebSocket.

Evidencia externa `webkit26-regression.result.json`, `webkit26-features.result.json`, código generado/baseline local y capturas ignoradas `categories-webkit26-before-390x844.png` / `categories-webkit26-after-{resolución}.png`. Se reprodujo y corrigió en el motor26.0; la confirmación posterior del teléfono físico es distinta y no se inventa. Las hipótesis e instrumentaciones de las secciones siguientes se conservan **como historia del diagnóstico**, no como causas aún propuestas para este error concreto. No se modificó ningún dato remoto, credencial, Data Protection ni configuración Render, y no hay nuevas migraciones.

Cierre Release: Publish**198archivos**, bootBlazor/JS/SkiaLinux presentes y sin archivos privados. **261candidatosdelrepo+198archivosdelpaquete** comparados contra8secretoslocales:0coincidencias, sin valores impresos ni conexiones remotas de la auditoría. EnsambladoSHA256 `2CD6F3DCC2C114D9EEF7C07D0C28F18EE495C274F06C84B21A5A96E4EF853FD9`. Diffcheck correcto; hosts7491/7492 yPG55441 detenidos, cero bases desechables locales restantes; capturas/resultados conservados. Commit/push autorizados; SHA Git y entrega de assets Render se comprueban después de publicar, sin modificar Auto-Deploy ni ejecutar deploy manual.

## Histórico — hipótesis de arranque y sesión en iPhone/iPad

El usuario confirmó iOS26, funcionamiento en tabletAndroid y redirección al acceso al consultar el diagnóstico desde el iPhone. Se añadió una ruta de compatibilidad de arranque, **sin afirmar que el problema original de WebSocket haya quedado demostrado**:

- `App.razor` inicia Blazor explícitamente mediante asset fingerprinted `js/app-start.js`, no mediante autostart paralelo.
- En iPhone/iPad (incluido iPad con identificación de escritorio), el cliente utiliza **SignalR LongPolling por HTTPS con credenciales same-origin**. No depende del canal WebSocket de WebKit. Android y escritorio conservan la negociación habitual/WebSockets. Es el transporte HTTP soportado por SignalR, no una simulación de interfaz ni un bypass de autorización. Puede realizar más solicitudes que WebSockets; no se cambiaron límites del hub ni configuración Render.
- Antes del circuito, `GET /_session` comprueba autenticación, securitystamp y cuenta activa:204si válida,401si no, siempre `no-store`. Las cuentas inactivas reciben también401/no-store en esa ruta desde el middleware previo. No expone información personal, no cambia contraseñas/roles ni añade una cuenta.
- HTML de una sesión antigua no inicia un circuito inválido: lleva al acceso conservando la URL local de retorno. Si la sesión caduca al restaurar una pestaña ya interactiva, muestra una acción explícita de acceso y **no recarga ni borra por sí sola los campos pendientes**. Los mecanismos de reconexión preexistentes mantienen su comportamiento; no se promete conservar un circuito perdido en todos los escenarios.
- El ciclo `pagehide/pageshow` cancela consultas obsoletas y reanuda un arranque previo interrumpido por BFCache. Guardias single-flight impiden llamar dos veces a Blazor.start. Si se interrumpió un inicio de circuito ya solicitado, ofrece recargar en vez de quedar suspendido o reiniciar repetidamente.

### Verificación del arranque actualizado

- WebKit con perfil de iPhone: circuito iniciado, **0WebSockets y28peticionesHTTPS de circuito** en el recorrido final; Categorías/biblioteca operativas, seis tamaños sin overflow/error global. Chromium con perfil Android: negociación normal y1WebSocket. Cero errores JavaScript de página en el recorrido final.
- Sesión caducada al inicio: redirección antes de cualquier solicitud de circuito y retorno `/categorias` preservado. Sesión caducada tras restaurar: mensaje de acceso sin borrar el nombre aún no guardado.
- WebKit móvil: crear categoría **solo local**, guardar lista con dos opciones y recuperar configuración tras recargar. Registro rápido local por LongPolling: borrador, subida/confirmación de imagen sintética y finalización correctos.
- Simulación del ciclo de vida ejecutando el JavaScript real: interrupción previa al arranque se recupera; una sola llamada a Blazor.start; sesión inválida redirige; interrupción de arranque ya solicitado ofrece recarga sin segunda llamada.
- Suite segura local **117aprobadas/0fallidas/10remotasomitidas de127**;18pruebas dirigidas de sesión/DP/diagnóstico también aprobadas tras los últimos ajustes. Se ampliaron las regresiones existentes del endpoint de sesión; código y certificados DP de producción intactos. Build0errores/advertencias y revisión independiente final **ship**, dos P2 de BFCache/401 de cuenta inactiva corregidos.

Evidencia externa `mobile-startup.result.json`, `save-smoke.result.json`, `ios-photo-smoke.result.json`, `startup-lifecycle.cjs` y capturas ignoradas `.impeccable/review/mobile-startup-*`. No se guardó ningún dato en Render/Neon/Cloudinary. **La captura y la redirección justifican manejar sesión y ofrecer el transporte alternativo; no prueban por sí mismas la causa original ni certifican el teléfono físico.** La siguiente comprobación debe hacerse sobre la nueva versión desplegada, sin dar por resuelto el incidente solo por subir GitHub.

Cierre de esta actualización: PublishRelease**198archivos**conbootstrap/Blazor/SkiaLinuxysinprivados;**260archivoscandidatosrepo+198delpaquete**comparadoscontra8secretoslocales,cero coincidencias,sin valoresimpresos. EnsambladoSHA256 `88F2EE69E1EC0E8DEBA57A864D96363B4DCCEB8379C8557C888A4E360DF9259E`. Diffcheck correcto, host7491 yPG55441detenidos/ceroDBsdesechablesrestantes;capturasresultadosretenidos. No configuraciónRender/Auto-Deploy/deploymanual/migraciones nuevas ni cambios de datos existentes/credenciales. PublicaciónGitHub autorizada,confirmarSHAtraspush.

## Nuevo dato del teléfono — diagnóstico del arranque

Tras publicar la protección del módulo, el usuario aportó una captura de Chrome en iPhone que sigue mostrando el error global, **«Cargando administrador de categorías…» y la ficha nueva todavía vacía**. No corresponde al estado de21categorías cargadas de la reproducción controlada anterior. Por tanto, aquella prueba no acredita corregido este incidente y no se debe cerrar como «Safari resuelto».

Para obtener el error real sin acceso al dashboard se añadió diagnóstico acotado del circuito: captura exclusivamente tipo/stack de excepciones de Components/SignalR/Http.Connections; correlación con el usuario autenticado desde el arranque de `/_blazor` y el CircuitHandler; máximo128circuitos/5errores por circuito/15minutos. No se retienen mensajes de excepción, cookies, datos de formularios ni cadenas de conexión. `GET /_diagnostics/interactive` exige rol Administrador, devuelve solo errores propios (máximo10) y `Cache-Control:no-store`. No modifica DB ni credenciales. Cinco tests comprueban aislamiento entre usuarios, omisión de mensajes privados, límites/concurrencia y fallo anterior al registro del circuito. Registro/captura/purga usan la misma exclusión mutua para no exceder límites o dejar colas huérfanas.

Esta instrumentación permite recoger la excepción del siguiente intento físico; **no se presenta como una corrección causal por sí misma**. La causa del arranque del iPhone sigue pendiente hasta correlacionar esa nueva traza.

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
