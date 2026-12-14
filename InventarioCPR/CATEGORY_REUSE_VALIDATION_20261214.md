# Prueba de tres categorías, nueve subcategorías y reutilización — 14/12/2026

**Informe histórico del diagnóstico sobre `3749b7a`.** Después el usuario autorizó corregir el bloqueo e implementar la exportación individual/múltiple a biblioteca: ambos terminados localmente, pendientes de aprobación visual, en `LIBRARY_EXPORT_AND_WEBKIT_FIX.md`. La herencia sigue sin implementar. Los resultados siguientes describen el baseline, no las capacidades de la versión local nueva.

## Alcance y destino

Pedido: crear tres categorías con tres subcategorías cada una, probar herencia y comprobar la copia de características desde otra subcategoría/biblioteca.

Se probó el código de `3749b7a` mediante navegador real sobre un anfitrión HTTPS local con ASP.NET Core Identity, cuenta ficticia y PostgreSQL loopback `127.0.0.1:55443`. Base nueva de pruebas, conexión validada mediante `TestDatabase.CheckLocal`, sin User Secrets ni conexiones remotas. Solo se aplicaron las migraciones **ya existentes** a esa base local vacía; no se generó ninguna migración. No se modificó Render, Neon, Cloudinary, Data Protection persistente ni credenciales reales.

## Datos creados desde la interfaz

| Principal | Subcategorías |
|---|---|
| PRUEBA · Informática | Laptops, Monitores, Impresoras |
| PRUEBA · Mobiliario | Sillas, Escritorios, Estantes |
| PRUEBA · Audiovisual | Cámaras, Proyectores, Audio |

12 categorías en total, nueve relaciones padre/hija, **cero activos y cero valores de activos**. Cada principal recibió una característica de control antes de crear sus hijas. Se verificó que las nueve subcategorías nacieron sin características.

Las tres principales pasan a agrupar y la interfaz muestra «Cada subcategoría tiene su propia ficha». Conservan sus definiciones previas, pero no las transmiten a sus hijas.

## Resultados funcionales del baseline

| Prueba | Resultado observado |
|---|---|
| Crear tres principales y tres hijas en cada una | Correcto; padres comprobados en PostgreSQL y persistencia tras recargar |
| Heredar las características de la principal | **No existe herencia automática.** Las nueve hijas comenzaron vacías. Fase 2 sigue sin implementar; esto no es una prueba aprobada de herencia |
| Laptops → Sillas y Laptops → Cámaras | Importación directa a la ficha correcta, con IDs nuevos y origen intacto |
| Copiar Color de selección con Rojo/Azul y Garantía decimal | Se conservaron opciones, tipo, unidad `meses`, ayuda, obligatoriedad y límites 0–60 |
| Editar Color de Sillas a Color del tapizado | Laptops conserva Color y Escritorios continúa vacío. No hay propagación entre copias |
| Importar a Monitores, donde Color ya es decimal | Color muestra Conflicto y no se puede seleccionar. Garantía sí se importa; no se sobrescribe Color |
| Reimportar características existentes | «Ya está en esta ficha», casillas deshabilitadas; sin duplicación |
| Copiar característica de una subcategoría **a la biblioteca** | **No existe esa acción en la interfaz actual.** El editor de característica no ofrece exportarla y la vista Biblioteca no tiene importación desde categoría. «Agregar desde biblioteca → Desde otra categoría…» copia a la ficha, no crea un elemento de biblioteca |
| Crear un elemento reutilizable en Biblioteca | Correcto: PRUEBA · Garantía reutilizable, decimal, meses, obligatorio y límites 0–60. Se agrega a los siete elementos iniciales de la biblioteca |
| Agregar ese elemento a Impresoras y Estantes | Correcto; ambas fichas vinculadas a la misma identidad de biblioteca, versión 1 |
| Publicar versión 2 con máximo 120 | Las fichas conservan versión 1 y máximo 60 hasta confirmar una actualización |
| Revisar y aplicar actualización solo en Estantes | Estantes usa versión 2 y máximo 120; Impresoras permanece en versión 1 |
| Impresoras → Proyectores | La importación conserva el vínculo de biblioteca y la versión 1 del origen |
| Biblioteca → Audio, después de la nueva versión | Usa versión 2; comprobado en WebKit de escritorio |

Se completaron 16 puntos de comprobación de creación, persistencia, comportamiento y límites. Las comprobaciones de ausencia de funciones verifican su ausencia: **no significan que esas funcionalidades estén terminadas**. El guion pudo retomarse tras corregir expectativas del propio guion (biblioteca inicial de siete elementos, valor del enum decimal, sincronización del render y orden determinista de lecturas). No se modificó código de la aplicación para obtener estos resultados.

## Navegadores y hallazgos de la prueba inicial

- **Chromium de escritorio:** creación de los doce registros y recorrido de copia, conflicto, edición independiente, biblioteca y versiones correcto.
- **WebKit 26 de escritorio:** importación Laptops → Cámaras, bloqueo de repetidos, biblioteca → Audio y recuperación tras recarga correctos.
- **Chromium táctil emulado:** selección de Monitores e importación/previsualización de Laptops en 360×800, 390×844, 768×1024, 1024×768, 1440×900 y 1920×1080. Se verificaron límites internos del panel y sus hijos y ausencia de overflow horizontal; sin incidencias en esas mediciones. No se ejecutó una nueva auditoría Axe completa ni una nueva suite automatizada.
- **Bloqueo reproducido en WebKit 26 con perfil iPhone 13 a390px:** después de abrir el selector del catálogo, buscar Cámaras y seleccionarla, la página dejó de responder a las consultas del navegador y a la captura de pantalla. Se reprodujo con clic y toque. El mismo origen de datos y la misma selección funcionan a1440px. Anular solo `reveal` o las anclas CSS en el navegador no lo resolvió; esos ensayos no son correcciones. **Causa todavía no identificada. No dar por aprobada la experiencia móvil WebKit.**
- En el recorrido WebKit se registró además un error de navegador relacionado con acceso a `/_session`; su relación con el bloqueo móvil no está confirmada. No hubo una excepción de aplicación correspondiente en los logs locales revisados. No atribuirlo a VPN, producción o un iPhone físico.

Esta prueba autenticada complementa, no repite ni sustituye, la evidencia anterior del rediseño hecha sin Identity. No se modificaron los estilos ni las reglas de negocio; falta investigar el bloqueo móvil. No se probó hardware real ni teclado virtual físico.

## Evidencia y conservación

- [Catálogo de doce registros · computadora](.impeccable/review/category-proof-three-groups.png)
- [Copia y conflicto · computadora](.impeccable/review/category-proof-copy-1440x900.png)
- [Copia y conflicto · tablet](.impeccable/review/category-proof-copy-768x1024.png)
- [Copia y conflicto · celular Chromium](.impeccable/review/category-proof-copy-390x844.png)
- [Principal que solo agrupa · sin herencia](.impeccable/review/category-proof-no-inheritance.png)

Capturas locales reales, ignoradas por Git. Guiones y JSON fuera del repositorio: `C:\Users\jose1\AppData\Local\Temp\opencode\category-proof-20261214` (`proof.cjs`, `proof.result.json`, `proof-data.json`, `captures.cjs`, `proof-captures.result.json`, `probe.cjs`). No compartir `proof-auth.private.json`.

Los doce registros y sus características se conservan en la base local `inventariocpr_category_proof_e7ace1c77baf4b71a14f5f7b7d41a899`; no se borraron al apagar el anfitrión. No aparecerán en Render ni en la base remota. Sin commit ni push de esta documentación.
