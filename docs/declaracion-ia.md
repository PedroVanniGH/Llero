# Declaración de uso de IA

Este documento registra cada uso de herramientas de inteligencia artificial en el proyecto, conforme a las políticas académicas.

| Fecha | Herramienta | Para qué se usó | Qué cambió el equipo | Cómo se verificó |
|-------|-------------|-----------------|----------------------|------------------|
| 13/10/2026 | Claude Code (Claude Opus 5.5) | UI del Issue #10 (rama `feature/HU-10-ui-login-pastillero`): estilos, login, registro, pantalla principal y componente gráfico del pastillero. Por decisión del equipo, la UI la hace la IA. | Decisiones del equipo: la grilla sigue el modelo (días × momentos), datos de ejemplo marcados hasta que exista la API de pastilleros, sin recuperación de contraseña. Falta la revisión de cada responsable de tema. | Compilación sin advertencias, 97 tests del dominio pasando y prueba manual en el emulador contra la API local (ingreso fallido, registro, sesión persistente, selección de casilleros, horizontal y cierre de sesión). |
