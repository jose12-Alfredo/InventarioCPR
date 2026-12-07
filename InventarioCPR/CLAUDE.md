# Instrucciones para Claude Code

@AGENTS.md

- `AGENTS.md` es la fuente principal de las reglas de desarrollo, Impeccable, responsive, usabilidad y documentación. Este archivo solo la importa: no añadir aquí reglas propias ni copias; cualquier cambio de reglas se hace en `AGENTS.md`.
- El estado y las decisiones del proyecto están en `.opencode/MEMORY.md`; consultarlo antes de modificar y actualizarlo según su protocolo.
- Impeccable en Claude Code: `%USERPROFILE%\.claude\skills\impeccable` es un enlace de directorio (junction) a la instalación global de OpenCode `%USERPROFILE%\.config\opencode\skills\impeccable` (4.7.0). Cargarla con la herramienta de skills, como exige `AGENTS.md`; no copiarla, reinstalarla ni incluirla en el proyecto.
