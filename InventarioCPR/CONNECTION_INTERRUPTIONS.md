# Interrupciones de conexión durante el registro — pendiente

**Estado:** problema documentado el 11/12/2026. **No se implementó ninguna corrección.** El usuario dejó esta mejora pendiente y autorizó solo el selector jerárquico de categorías. Cualquier corrección futura necesita su propia aprobación.

## Qué ocurrió

Durante la prueba de Muebles › Sillas en Render (base de pruebas, 10/12/2026, 21:05 UTC), la conexión de la página se interrumpió unos 19 segundos. La consola mostró:

> Connection disconnected with error 'Error: Server returned an error on close: Connection closed with an error.'

La página se reconectó al mismo formulario. El servidor no se reinició. La categoría elegida justo antes del corte no llegó al servidor y hubo que elegirla otra vez.

## Causa comprobada y causa no comprobada

- **Comprobado en local:** si el navegador no logra enviar nada durante unos 30 segundos, el servidor cierra la conexión (límite normal de SignalR) y aparece exactamente el mismo mensaje. Al reconectar, nadie vuelve a enviar los cambios que se perdieron: la pantalla y el servidor quedan distintos.
- **No comprobado:** por qué se interrumpió la red ese día. Pudo ser la red local, el trayecto, el navegador o el servidor. **No hay evidencia para atribuirlo a Render.** Una medición posterior de 9 minutos no tuvo fallos (170 consultas, mediana 0,55 s, máximo 1,9 s). El diagnóstico interno no registró errores. Para confirmarlo harían falta las métricas y registros de Render de ese minuto.

## Simulaciones realizadas (local, datos ficticios, Chrome)

| Momento del corte | Resultado actual |
|---|---|
| Formulario ya lleno, corte de 20 s | Se conserva todo |
| Tres clics en Guardar durante una pausa | Un solo activo |
| Corte justo al guardar o finalizar | Un solo activo, bien guardado |
| Foto guardada pero respuesta perdida | Una sola foto; al elegirla otra vez la reconoce |
| Elegir categoría durante el corte | Hay que elegirla otra vez |
| **Escribir durante el corte** | **La pantalla muestra lo nuevo y dice «Borrador guardado», pero se guarda lo anterior** |
| Elegir una foto durante el corte | No aparece |
| Corte durante la subida de una foto | Botón bloqueado cerca de 60 s; el reintento fue irregular |
| Subida lenta de más de 30 s | La propia subida puede provocar la desconexión |
| Más de 3 minutos sin conexión | La página se recarga y se pierde lo no guardado |
| Recargar la página | Se pierde lo no guardado, sin aviso |

**Duplicados:** ninguna prueba generó activos, fotografías, finalizaciones ni periodos duplicados. La protección del servidor funciona.

No se probaron WebKit/iPhone físico ni un reinicio del servidor.

## Recomendación vigente

Mientras no se corrija:

- Guardar el borrador con frecuencia y comprobar que la ficha guardada coincide con la pantalla.
- Si aparece la ventana de reconexión, esperar a que desaparezca y volver a elegir o escribir lo último antes de guardar.
- No subir fotografías con una conexión inestable.

La propuesta técnica (reenviar cambios perdidos, copia de recuperación en el dispositivo, avisos, fotografías independientes de la conexión y registro de cortes) quedó presentada el 11/12/2026 y **no está aprobada**. Se recomienda resolverla antes de registrar el primer activo real (paso 13 de `PRODUCTION_SETUP.md`).
