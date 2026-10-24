# Contexto para Claude Code — Proyecto Llero

Este archivo existe para que cualquier integrante del equipo que abra Claude Code en este repositorio tenga el mismo contexto del proyecto y las mismas reglas de trabajo.

---

## Especificación del proyecto

**Producto:** "Llero" (nombre provisorio). Organizador de medicamentos que imita un pastillero de cajitas: se cargan las pastillas de la semana, la app avisa cuándo tomar cada una y registra si se tomó. Solo Android. Solo en español.

### Stack

- **App:** .NET MAUI (Android), MVVM con CommunityToolkit.Mvvm. Alarmas con notificaciones locales (la alarma nunca depende del servidor). Token en SecureStorage. Cola local de respuestas cuando no hay conexión.
- **API:** ASP.NET Core + EF Core (Npgsql) + ASP.NET Core Identity con JWT. La app nunca se conecta directo a la base.
- **Base:** PostgreSQL en Neon. Hosting: Azure App Service F1 (Windows).
- Endpoint `/revisar-tomas` llamado por cron-job.org cada 5 min, protegido con clave secreta en un encabezado, idempotente; marca "Sin confirmar" las tomas vencidas.
- Aviso al cuidador: v1 = resaltado al abrir la app. Push con Firebase Cloud Messaging = opcional, más adelante.

### Roles

- **Paciente.** **Cuidador:** solo lectura del pastillero y el historial del paciente vinculado. **Profesional** _(opcional, más adelante si da el tiempo; ver issue #21)_: carga y modifica tratamientos; la dosis que indica queda bloqueada para el paciente. Prioridad: primero Paciente y Cuidador.
- **Perfil a cargo:** perfil sin cuenta propia (por ejemplo un niño) gestionado por completo por el titular de la cuenta.
- Vínculos por código de invitación; varios cuidadores por paciente; el paciente puede desvincular. Una persona puede tener varios roles.
- Login con usuario/email y contraseña, sesión persistente.

### Medicamento

Tipo (pastilla, cápsula, inyección, jarabe, gotas), nombre, dosis, color, forma, horario (hora fija por momento del día o cada X horas, recalculado desde la toma real), días, fecha de inicio y fin opcional, stock y umbral de aviso de reposición, indicaciones en texto.

### Pastillero

Modelo con días (7 o 1) y momentos por día (1 a 4), cada momento con hora configurable. Casilleros con varias pastillas. Un pastillero por perfil en la v1 (decisión del equipo, 19/10; el modelo queda preparado para varios: alcanza con quitar el índice único de `Pastilleros.PerfilId`). Plantillas para reponer con un botón. Se renderiza como un pastillero REAL visto desde arriba (Microsoft.Maui.Graphics o SkiaSharp), en vertical y horizontal, con zoom; carga arrastrando o con botones (configurable). Es un componente aislado que recibe el modelo y el contenido de cada casillero, porque su apariencia se va a iterar.

La distribución física puede ser generada por Llero o personalizada con forma, filas y columnas. El dominio interpreta si los días van en filas, columnas o en recorrido secuencial y devuelve la posición de cada casillero. No usa cámara ni IA en la primera versión y no cambia la agenda de tomas. Ver `docs/diseno/pastilleros-personalizados.md`.

### Estados de una toma

`Pendiente`, `Pospuesta`, `Tomada`, `No tomada`, `Sin confirmar`.

- `Pendiente` → `Tomada` / `No tomada` / `Pospuesta` por respuesta del usuario.
- "Ahora la tomo": vuelve a sonar a los 5 min (configurable), máximo 2 veces; después solo `Tomada` o `No tomada`.
- Sin respuesta: suena 1 min (configurable), vuelve a sonar a los 5 min (configurable); si sigue sin respuesta → `Sin confirmar`.
- Marcar tomada solo entre 15 min antes y 15 min después del horario, con advertencia; fuera de ese rango, excepción.
- Una respuesta que llega tarde puede corregir un `Sin confirmar`. El usuario puede corregir una respuesta desde el historial.
- `Tomada` descuenta stock; en el umbral o menos, aviso de reposición.

### Historial

Exportable a PDF.

### Pantallas

Login, pastillero principal, panel de modelos, nueva pastilla, alarma, historial.

### Accesibilidad

Botones de al menos 44 dp, textos grandes, la información nunca solo por color, todo usable sin arrastrar.

---

## Reglas de trabajo

### Código

- Cambios chicos y revisables. Antes de escribir código, resumí qué vas a hacer y qué archivos vas a tocar.
- Si algo es ambiguo o contradice la especificación, preguntá antes de inventar.
- No agregues funcionalidades, paquetes ni pantallas que no se pidieron.
- Comentarios y nombres del dominio en español; convenciones de C# (PascalCase, etc.).
- Al terminar cada tarea, explicá qué hiciste y por qué, cómo probarlo y qué conceptos usaste (eventos, excepciones, genéricos, colecciones): el equipo tiene que poder defender cada línea ante el profesor.
- Una clase por archivo. Clases con responsabilidad real. Nada de nombres genéricos como "Manager" o "Sistema". Herencia solo si es una relación "es un".
- Validaciones con excepciones propias del dominio y mensajes claros para el usuario.
- Tests unitarios para la lógica del dominio.

### Git y GitHub

- Trabajá siempre en la rama que indica la tarea (`feature/HU-XX-descripcion` o `fix/descripcion`), creada desde main actualizada. **Nunca commit ni push directo a main.**
- Commits chicos, en español y descriptivos.
- Al terminar, abrí un Pull Request que referencie el Issue (`Closes #12`), con qué cambia, cómo probarlo y qué criterios de aceptación cubre.
- **Nunca subas secretos.** Respetá el `.gitignore`. Los secretos van en User Secrets.
