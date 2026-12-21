# Puesta en marcha con datos reales

Guía para comenzar a inventariar los activos reales de CPRSA, DMA y MAA. El código necesario **ya está hecho y probado en local (10/12/2026)**. No se creó ninguna base, cuenta ni credencial real, y no se modificó Cloudinary ni Render. En Neon solo se actualizó la base de pruebas. Cada paso marcado con 🔒 necesita autorización propia del usuario.

## 1. En pocas palabras

- Los datos reales empiezan en una **base nueva y vacía**. La actual queda solo para pruebas, sin borrar nada.
- La aplicación publicada en Render pasa a ser **la de uso real**. Las pruebas se hacen únicamente en esta computadora.
- Las fotos siguen en la misma cuenta de Cloudinary, en una **carpeta separada**.
- Antes del primer activo real debe existir un **respaldo que ya se haya recuperado con éxito**.
- No hace falta contratar ni instalar nada para empezar. Los límites gratuitos están en la sección 9.

## 2. Cómo queda cada servicio

| Servicio | Hoy | Uso real | Desarrollo y pruebas |
|---|---|---|---|
| Neon | Un proyecto; la aplicación usa la rama `test-migracion-inicial` | **Proyecto nuevo** gratuito, por ejemplo `inventariocpr-real` | El proyecto actual, sin cambios |
| Render | Un servicio que, según la documentación, usa la base de pruebas | El mismo servicio, con variables nuevas y publicación manual | Ninguno; se prueba en `localhost` |
| Cloudinary | Una cuenta y una clave | La misma cuenta, clave propia y carpeta `inventariocpr` | Otra clave y la carpeta de pruebas actual |
| Data Protection | Certificado C, más A y B anteriores | **Certificado nuevo** exclusivo, sin anteriores | C, A y B se conservan |
| Cuentas | Una cuenta de administración | Cuentas nuevas, una por persona | La cuenta actual |

**Por qué un proyecto nuevo y no otra rama de Neon.** Una rama hija conserva las contraseñas de la rama original salvo que esta sea protegida, que es una función de pago ([ramas protegidas](https://neon.com/docs/guides/protected-branches)). Dos proyectos no comparten contraseñas, y el plan gratuito permite varios ([planes](https://neon.com/docs/introduction/plans)). La rama `production` existente no se usa ni se toca.

**Por qué no una segunda cuenta de Cloudinary.** Su [política de uso](https://cloudinary.com/trust/aup) prohíbe abrir varias cuentas para ampliar el consumo. La separación es por carpeta y clave. Límite conocido: las dos claves llegan a la misma cuenta. El riesgo es bajo porque la aplicación nunca borra ni sobrescribe fotos, y por eso también se respaldan aparte.

## 3. Cómo se evita confundir los entornos

La identidad no depende del nombre de la base ni de su dirección. Cada base guarda **una ficha permanente**: `Produccion` o `Pruebas`, y un identificador único. No se puede cambiar ni borrar, y viaja en los respaldos.

| Intento | Resultado comprobado |
|---|---|
| La aplicación no declara entorno y se conecta a la base real | No arranca |
| Declara producción con el identificador de otra base, o sin él | No arranca |
| Declara producción apuntando a la base de pruebas conocida | No arranca |
| Declara producción con la carpeta de fotos de pruebas | No arranca |
| Un equipo de desarrollo intenta abrir la base real | No arranca |
| Una prueba automatizada apunta a cualquier otro destino | Se detiene antes de conectarse |
| Una prueba llega a una base marcada como real por otra dirección | Se detiene; no ejecuta nada |
| Alguien escribe una prueba nueva que elige la base por su cuenta | La suite falla y señala el archivo |

Todas las pruebas obtienen su base en un único lugar, `InventarioCPR.Tests/TestDatabase.cs`. Una base sin ficha solo puede usarse como pruebas: la de Neon la recibirá cuando se autorice su migración.

## 4. Configuración exacta

### Uso real: variables de Render 🔒

| Variable | Valor |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `AllowedHosts` | Dirección del servicio actual |
| `Operation__Environment` | `Produccion` |
| `Operation__DatabaseId` | El identificador que muestra la herramienta al preparar la base |
| `ConnectionStrings__Database` | Conexión **con** `-pooler` del proyecto nuevo, con la cuenta `inventariocpr_app` |
| `ConnectionStrings__DataProtection` | **Quitar** si existe; se usa la misma base |
| `Security__EnableIdentity` | `true` |
| `Inventory__ProductionWritesEnabled` | `true` |
| `Inventory__PhotosEnabled` | `true` |
| `DataProtection__UseDatabase` | `true` |
| `DataProtection__Certificate__Base64` y `__Password` | Certificado nuevo |
| `DataProtection__PreviousCertificates__*` | **Quitar.** Pertenecen a la base de pruebas |
| `Cloudinary__CloudName` | La cuenta actual |
| `Cloudinary__ApiKey` y `__ApiSecret` | Clave nueva para uso real |
| `Cloudinary__AssetFolder` | `inventariocpr`. No puede contener «prueba» ni «test» |
| `Cloudinary__TestAssetFolder` | **Quitar.** Es el nombre anterior de la misma opción |
| `Inventory__DefaultCodePrefix` | Prefijo general de los códigos. Sin ella se usa `EQ` |

Nunca en Render: `NeonDevelopmentApp__*`, `NeonMigrationTest__*`, `Inventory__AllowAnonymousLocalTests`, `INVENTARIOCPR_*`, la conexión del propietario ni la de respaldo.

### Desarrollo y pruebas: User Secrets de esta computadora

No hay que cambiar nada para seguir desarrollando. **La conexión real nunca se guarda aquí.** Recomendado cuando el usuario lo autorice: quitar `ConnectionStrings:NeonDirect`, credencial de una rama que el uso diario no necesita, y `RenderDeployment:DataProtection:Certificate` después de guardarlo en un gestor de contraseñas.

### Cuentas de la base real

| Cuenta | Permisos | Dónde vive |
|---|---|---|
| Propietaria (la crea Neon) | Crear y cambiar tablas | Solo en el gestor de contraseñas; se usa para preparar y actualizar |
| `inventariocpr_app` | Leer, agregar y modificar. No puede borrar activos, tablas ni historial, ni apagar protecciones | Render |
| `inventariocpr_respaldo` | Solo leer | Se pega al respaldar |

Las crea la herramienta. Con la cuenta limitada se ejecutaron los recorridos reales de cuentas y categorías y 85 pruebas existentes de registro, fotos, categorías y asignaciones: 79 pasaron. Las otras 6 no ejercitan la aplicación con esa cuenta, sino que la propia prueba borra activos, crea objetos o apaga protecciones, o supone que no existen tablas de usuarios.

## 5. Qué contiene la base nueva

45 tablas y **25 filas**: 12 registros de migraciones, 7 bloques de la biblioteca (Marca, Modelo, Número de serie, Procesador, Memoria RAM, Almacenamiento y Sistema operativo), la ficha de entorno, 3 perfiles y el primer administrador con su perfil (2 filas). No hay categorías, empresas ni personas.

Se cargan **desde las pantallas de la aplicación**, sin copiar nada de la base de pruebas, para que cada alta quede con su autor:

1. Empresas: CPRSA, DMA y MAA con el nombre que confirme el usuario. Razón social e identificación fiscal son opcionales.
2. Sedes y ubicaciones, áreas y departamentos, y personas. Todo se puede completar después.
3. Categorías y fichas.

### Categorías de la base de pruebas: qué conviene repetir

Consulta de solo lectura del 10/12: 23 categorías, 81 activos y 13 borradores.

| Categoría actual | Recomendación |
|---|---|
| Laptop | Conservar la idea y sus 7 bloques. **No copiar** los campos «Atributo ficticio histórico» |
| Computadora de escritorio | Conservar con los mismos 7 bloques |
| Monitor | Conservar: Marca, Modelo, Número de serie |
| Llaves | Conservar: Acceso que abre, Tipo de llave, Cantidad de copias, Llave maestra |
| Cosina | Conservar como «Cocina»: Color, Marca, Modelo, Número de serie |
| Muebles | Conservar como principal, con subcategorías |
| COOLERS | Decidir si hace falta; hoy no tiene ficha ni activos |
| Otro dispositivo | Conservar solo si se necesita un lugar para lo que no encaja |
| Portatil y Portatiles | No repetir: duplican Laptop |
| Las 13 que empiezan con `VALIDA_` | No repetir: son pruebas |
| Bloques `LEGACY_*` y `VALIDA_*` de la biblioteca | No repetir |

Propuesta inicial para que el usuario la ajuste: **Equipo de computación** › Laptops, Computadoras de escritorio, Monitores, Cargadores · **Muebles** › Sillas, Escritorios, Archivadores · **Cocina** · **Llaves**.

Los cinco activos `EQ_1` a `EQ_4` y `EQ-5` de la base de pruebas nunca se confirmaron como reales ni como ficticios. Si alguno existe, se registra de nuevo en la base real con su fotografía; no se copia.

## 6. Orden de puesta en marcha

| Paso | Quién | Listo cuando |
|---|---|---|
| 1. Actualizar Identity a 10.0.16 (sección 12) | — | **Hecho en local el 10/12/2026**: 172 pruebas aprobadas y sin avisos de seguridad |
| 2. En Render: **Auto-Deploy en Off** | Usuario | **Hecho el 10/12/2026**, según confirmó. Un envío a GitHub ya no publica solo |
| 3. Aplicar `OperationalReadiness` a la base de **pruebas** y marcarla como Pruebas | — | **Hecho el 10/12/2026**: 44 tablas y 1656 filas conservadas, cero pendientes |
| 4. Commit y envío a GitHub | — | **Autorizado el 10/12/2026.** La versión está en `main`; después, publicarla en Render contra la base de pruebas y revisarla |
| 5. Crear el proyecto Neon nuevo con PostgreSQL 18 🔒 | Usuario, en su cuenta | Existe, vacío, en la región de la actual |
| 6. Crear el certificado y guardarlo, con su contraseña, en dos lugares seguros 🔒 | Usuario con ayuda | Las dos copias se abren |
| 7. Tarea `preparar` con la conexión propietaria 🔒 | Usuario escribe la contraseña del primer administrador | Muestra «Estructura al día» y las dos variables para Render |
| 8. Tarea `cuenta-base`, una vez para la aplicación y otra para respaldos 🔒 | Usuario, con contraseñas de su gestor | Existen las dos cuentas |
| 9. Crear la clave de Cloudinary y activar sus respaldos 🔒 | Usuario, en su panel | «Enable automatic backup» activo |
| 10. Anotar las variables actuales de Render, cambiar todas las de la sección 4 juntas y publicar la versión aprobada 🔒 | Usuario | Se puede entrar y abajo a la izquierda dice «Inventario operativo · Información real» |
| 11. Crear las cuentas de las personas, las empresas, sedes y categorías | Usuario | Revisadas en pantalla |
| 12. Primer respaldo, con la carpeta del certificado, y **recuperación de prueba** (sección 7) | Asistente y usuario | «Las filas y los contadores son idénticos» |
| 13. Registrar el **primer activo real** con foto, asignarlo y consultarlo | Usuario | Se ve completo desde computadora y celular |
| 14. Respaldar otra vez, comprobar que incluye ese activo y su foto, y continuar con una tanda de 10 | Usuario | Sin correcciones pendientes |

No registrar activos antes de completar el paso 12.

**Para volver atrás.** Hasta el paso 12 no hay datos reales: basta restaurar las variables anotadas en el 10. Desde el 13 nunca se vuelve a la base de pruebas: se corrige hacia adelante o se recupera un respaldo.

## 7. Herramienta de operaciones

Programa de consola `InventarioCPR.Operations`. Corre en esta computadora, no se publica en Render y no requiere instalar PostgreSQL. Desde la carpeta de la solución:

```powershell
dotnet run --project InventarioCPR.Operations -c Release
```

Muestra un menú. Las conexiones y contraseñas se pegan, no se ven al escribir y no se guardan. Cada cambio pide escribir una palabra de confirmación y muestra antes el servidor de destino.

| Tarea | Qué hace |
|---|---|
| `estado` | Muestra a qué base se conecta, su entorno y cuánto contiene. Solo lee |
| `respaldar` | Copia la base, las fotografías originales, las evidencias de mantenimiento y los certificados, todo cifrado, y lo vuelve a abrir para comprobarlo |
| `verificar` | Abre un respaldo completo y revisa cada archivo. No necesita internet |
| `restaurar` | Reconstruye la base en otra **vacía** y compara todo. Nunca escribe sobre información existente |
| `extraer` | Saca las fotografías, las evidencias y los certificados a una carpeta |
| `comprobar-archivos` | Compara la base con el almacenamiento y nombra cada fotografía o evidencia perdida o alterada. Solo lee |
| `reponer-archivos` | Vuelve a subir a Cloudinary solo las fotografías y evidencias que falten. Nunca reemplaza una existente. `reponer-fotos` sigue funcionando y hace lo mismo |
| `actualizar` | Aplica los cambios de estructura de una versión nueva. En producción respalda antes, obligatoriamente, y compara cada fila anterior |
| `preparar` | Prepara una base nueva y vacía |
| `administrador` | Recupera el acceso cuando nadie puede entrar como administrador |
| `cuenta-base` | Crea o cambia la contraseña de las cuentas limitadas |

### Qué incluye un respaldo

| Incluido | Cómo se comprueba |
|---|---|
| Todas las tablas: activos, características, categorías, formularios, empresas, personas, asignaciones, historiales, usuarios y permisos | Cantidad de filas y huella de cada tabla, leídas en un mismo instante |
| Las **imágenes originales**, no solo sus referencias | Huella SHA-256 de cada una contra la registrada al subirla |
| Las **evidencias de mantenimiento**: fotos, facturas, comprobantes, informes y PDF, con el mantenimiento al que pertenecen | Huella SHA-256 y tamaño de cada una contra los registrados al subirla |
| Contadores de códigos, llavero y certificados | Huella de cada archivo |

- **Cifrado** AES-256 con una contraseña de 16 caracteres o más. Detecta cualquier alteración. **Sin la contraseña no hay forma de abrirlos**: guardarla en el gestor de contraseñas y en un segundo lugar seguro.
- **Las fotos y evidencias se descargan una sola vez.** Los respaldos siguientes solo bajan las nuevas.
- Si falta una fotografía o evidencia, el respaldo se guarda pero se anuncia **incompleto** («ADVERTENCIA: RESPALDO INCOMPLETO») y el resultado es de error (código 2). `actualizar` no continúa con un respaldo incompleto.
- La herramienta rechaza carpetas dentro del proyecto, y Git ignora `*.icpr`, `*.dump` y `*.backup`.
- Copiar la carpeta **completa**, con `fotos` y `evidencias`, a otro dispositivo o a la nube de la empresa. Una copia en la misma computadora no protege de perderla.

| Cuándo | Conservar |
|---|---|
| Cada día con cambios, dos veces durante la carga inicial y antes de toda actualización | 14 diarios, 8 semanales, 12 mensuales |

Para borrar respaldos viejos se elimina su carpeta con fecha. **No borrar `fotos` ni `evidencias`**: las comparten todos.

Los planes gratuitos no bastan por sí solos: Neon permite volver atrás **6 horas** ([límites](https://neon.com/faqs/free-plan-limits-and-quotas)) y Cloudinary trae los respaldos **desactivados** ([respaldos](https://cloudinary.com/documentation/backups_and_version_management)).

### Comprobar la recuperación

Antes del primer activo real, y después una vez por mes: `verificar`, `restaurar` en una base local vacía, `extraer` y abrir diez fotos y varias evidencias. Anotar fecha y resultado, y borrar la base local y la carpeta extraída porque contienen datos reales.

### Si algo falla de verdad

1. No borrar nada. Poner `Inventory__ProductionWritesEnabled` en `false`.
2. `respaldar` el estado actual en una **carpeta distinta**, aunque esté dañado.
3. Crear un proyecto Neon vacío y `restaurar --destino-remoto` el último respaldo bueno.
4. `cuenta-base` para la aplicación en el proyecto recuperado. Las cuentas de base no viajan en el respaldo; las de las personas sí.
5. `comprobar-archivos` y, si se perdieron fotos o evidencias en Cloudinary, `reponer-archivos`.
6. Con autorización, cambiar solo `ConnectionStrings__Database`. El identificador es el mismo.

## 8. Rutina para cada actualización

Sirve para Mantenimientos, Incidencias, Gastos, Reportes y cualquier cambio, mientras el inventario se usa a diario.

| Paso | Qué se hace | No continuar si… |
|---|---|---|
| 1. Desarrollo local | Cambio y pruebas en esta computadora | Falla la suite o la revisión de pantallas |
| 2. Datos ficticios | `actualizar` sobre la base de pruebas, con autorización, y recorrido real | Cambió alguna fila anterior |
| 3. Respaldo | `respaldar` producción. Obligatorio si hay cambios de estructura | Queda incompleto |
| 4. Migración | `restaurar` ese respaldo en una base local y `actualizar` allí primero, guardando el respaldo previo en otra carpeta. Después, con autorización, producción | Hay diferencias en el ensayo |
| 5. Publicación | Con autorización, *Manual Deploy › Deploy a specific commit* en Render ([guía](https://render.com/docs/deploys)) | Falta el paso 4: la aplicación no arranca con migraciones pendientes |
| 6. Comprobación | Entrar, consultar un activo, abrir una foto y comparar los conteos con `estado` | Algo no coincide |

- Las migraciones **agregan**. Nada que borre o transforme datos va en la misma entrega. **Nunca se elimina ni se reinicia la base real como parte de una actualización.**
- Si la versión nueva falla, volver a la anterior desde Render. Reutiliza las variables de aquella publicación ([detalle](https://render.com/docs/rollbacks)): confirmar que apunten a la base real. No usar el retroceso (`Down`).
- `actualizar` renueva los permisos de las cuentas limitadas sobre las tablas nuevas.

## 9. Límites gratuitos que conviene conocer

- **Render** duerme el servicio tras 15 minutos sin uso; la primera visita espera cerca de un minuto. También puede reiniciarlo en cualquier momento, y recomienda un plan pago para uso continuo ([detalle](https://render.com/docs/faq)). Lo que esté escrito sin guardar se pierde si hay un reinicio; los borradores guardados no.
- **Neon** ofrece 1 GB por proyecto; la base actual ocupa 12 MB. Se suspende tras 5 minutos sin uso y despierta solo.
- **Cloudinary** ofrece 25 créditos mensuales entre espacio, transformaciones y descargas ([plan gratuito](https://cloudinary.com/documentation/developer_onboarding_faq_free_plan)). El primer respaldo descarga todas las fotos una vez. Revisar el consumo cada semana durante la carga inicial.

Primer gasto que tendría sentido, solo si molesta la espera o se usa todo el día: Render. Después, el historial más largo de Neon.

## 10. Qué se implementó

| Tema | Dónde |
|---|---|
| Candado de dos niveles y clasificación histórica | Migración `20261210172516_OperationalReadiness`, `SUBCATEGORIES.md` |
| Entornos y pruebas | `DatabaseEnvironment.cs`, `TestDatabase.cs`, `EnvironmentSeparationTests.cs` |
| Contraseñas y cuentas | `SecurityEndpoints.cs`, `AccountPages.cs`, `SECURITY.md` |
| Preparación, respaldo, recuperación y actualización | Proyecto `InventarioCPR.Operations`, `OperationsTests.cs` |

## 11. Ensayos ejecutados el 10/12, solo en local y con datos ficticios

- **Producción simulada**: PostgreSQL local con conexión cifrada y verificada, preparado como `Produccion` con la herramienta, y la aplicación **publicada** en modo producción conectada con la cuenta limitada. Cuatro configuraciones equivocadas impidieron el arranque; la correcta funcionó.
- **Respaldo y recuperación** de esa base con la cuenta de solo lectura: 45 tablas idénticas. Una sesión abierta antes del respaldo siguió siendo válida en la base recuperada, lo que demuestra que el llavero y el certificado se recuperaron.
- **Fotografías**, con un almacén simulado: descarga única, imagen faltante, copia dañada, huella distinta, extracción idéntica y reposición de una sola foto perdida.
- **Versión anterior**: un respaldo hecho antes de la migración nueva se recuperó en su propia versión y después se actualizó conservando sus filas.
- **Herramienta**: menú probado en una ventana real de consola; la contraseña no aparece en pantalla.

## 12. Qué falta o no se comprobó

- **Seguridad de Identity, resuelto en los paquetes el 10/12/2026.** [CVE-2026-136581](https://github.com/advisories/GHSA-47j5-f64q-w7xc), moderado, afecta a las llaves de acceso (passkeys), que InventarioCPR no usa. Se pasó de 10.0.9 a 10.0.16. Una parte del componente viene con el entorno de ASP.NET: en Render lo aporta la imagen `aspnet:10.0` al construir, así que la primera publicación debe hacerse con *Clear build cache & deploy* para tomar la más reciente. Esta computadora conserva el entorno 10.0.14, solo para desarrollo.
- Respaldar y recuperar las **fotografías** con Cloudinary real: es el paso 12. La base de pruebas de Neon (PostgreSQL 18) sí se copió y se recuperó idéntica en esta computadora (PostgreSQL 17), sin sus 49 fotos.
- Respaldar, reponer y limpiar **evidencias de mantenimiento** con Cloudinary real. El ciclo completo se probó el 21/12 solo con almacenamiento local (`MAINTENANCE.md` §12).
- Que una foto repuesta en Cloudinary vuelva a verse en la aplicación. Está programado, pero solo se confirma con Cloudinary real.
- La configuración del panel de Render y el estado de la rama `production` de Neon, que no se consultaron.
- Que Cloudinary permita una segunda clave. Si no la permite, la separación queda solo por carpeta.
- El límite de acceso es de 5 intentos por minuto **para toda la aplicación**, no por persona. Se conservó. Si varias personas entran a la vez verán «Espere un minuto».
- El comportamiento en un iPhone físico.
