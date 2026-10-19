# Horario "cada X horas" y alarmas

Propuesta para acordar en equipo antes de codear. Resuelve la decisión pendiente del #12:
*"Cómo se relaciona el horario del medicamento con los momentos del pastillero (hora fija vs. cada X horas)"*.

## 1. Configuración

- El medicamento cada X horas se pone en un casillero (día + momento), igual que los de hora fija.
- La **hora del momento es la hora de la primera toma**.
- El medicamento indica **cada cuántas horas** y **cuántas veces por jornada**.
- Regla: **veces × intervalo ≤ 24 h**. Si no se cumple, `DatoInvalidoException` con un mensaje claro.
- Un medicamento cada X horas puede estar en **un solo casillero por día** (si no, se arman dos jornadas superpuestas). Los de hora fija sí pueden repetirse (mañana y noche).

## 2. Jornada

- Cada casillero genera una **jornada**: la serie de tomas de ese día.
- Las tomas pueden caer después de medianoche y **siguen siendo del casillero de su jornada**.
  El casillero dice de dónde sale la pastilla; la hora de la toma dice cuándo suena.
- La **vigencia** (fecha de inicio y fin) se controla con la fecha de la jornada, no con la del reloj:
  si la jornada es vigente se generan todas sus tomas.

Ejemplo: cada 6 h, 4 veces, empieza a las 12.

| Casillero (jornada) | Toma 1 | Toma 2 | Toma 3 | Toma 4 |
|---|---|---|---|---|
| Lunes | lun 12:00 | lun 18:00 | mar 00:00 | mar 06:00 |
| Martes | mar 12:00 | mar 18:00 | mié 00:00 | mié 06:00 |

## 3. Atrasos

- Marcar "Tomada" sigue siendo dentro de ±15 min (sin cambios).
- Si el usuario se atrasa, la app le ofrece **reacomodar las tomas que quedan de esa jornada** a partir de la
  **hora real** en que la tomó (la indica el usuario; no se usa la hora en que lo registra).
- Se reacomodan todas las siguientes de la jornada que **no tengan respuesta del usuario**.
- **No se mueve ningún medicamento de casillero.** Solo cambian horas.
- La app nunca saltea ni junta tomas: eso es una decisión médica.

## 4. Entre jornadas

- La primera toma de una jornada es **la más tardía entre la hora configurada y (última toma real de la jornada anterior + intervalo)**.
  Así nunca se toma antes de tiempo.
- Si veces × intervalo < 24 h, el atraso se recupera solo. Si es exactamente 24 h, el corrimiento persiste
  (es correcto: el tratamiento es continuo). En ese caso la app **sugiere** actualizar la hora del momento.
- **Volver al horario original:** el usuario puede pedirlo. La app avisa que ese intervalo va a ser más corto
  ("consultá a tu médico") y, si confirma, la próxima jornada arranca a la hora configurada por esa única vez.

## 5. Otras reglas

- Los **cambios de configuración** (intervalo, veces, hora del momento) valen **desde la próxima jornada**; lo ya generado no se toca.
- Una toma `NoTomada` o `SinConfirmar` **cuenta** como una de las veces (el tratamiento no se estira solo),
  y la siguiente se calcula desde la hora programada (no hubo toma real).
- _(Opcional, ver #21)_ Tratamiento cargado por un **Profesional**: el paciente puede reacomodar (registra lo que pasó) pero no cambiar la configuración.

## 6. Quién genera las tomas

- La **API** genera y guarda las tomas (fuente de verdad: `/revisar-tomas`, historial y cuidador las necesitan en la base).
- Cada toma tiene una identidad natural: **medicamento + jornada + parte del día + número de toma**, con índice único en la base.
  La parte del día hace falta porque un medicamento de hora fija puede estar en dos casilleros el mismo día (mañana y noche).
  Generar dos veces no duplica.
- La **App** descarga las tomas de los próximos 2–3 días y programa las alarmas locales (suenan sin internet).
- Si reacomoda sin conexión, la App hace la cuenta con el mismo código de `Llero.Dominio` y manda el cambio por la cola offline.

## 7. Alarma con varios medicamentos

- **Una alarma por horario, no por toma.** Se agrupan las tomas con la misma `FechaHoraProgramada`.
- La pantalla muestra una fila por medicamento con sus botones (La tomé / No la tomé / Ahora) y un atajo "Tomé todas".
- "Tomé todas" confirma cada toma por separado: si una falla (por ejemplo, sin stock), las demás se registran igual
  y el error se muestra solo en esa fila.
- La alarma se apaga cuando todas tienen respuesta; las que faltan siguen su circuito (re-sonar, Sin confirmar).
- La notificación de Android abre esta pantalla (admite pocas acciones; como mucho "Tomé todas").

## 8. Problema aparte: zona horaria

`Toma` usa `DateTime` sin zona. La API corre en Azure (UTC) y el usuario está en Argentina (UTC−3):
`/revisar-tomas` marcaría como vencidas tomas que están 3 horas en el futuro.
Guardar en UTC (o `DateTimeOffset`) y convertir a hora local solo para mostrar.

## Cambios respecto de la especificación

- Se agrega "cuántas veces por jornada".
- "Recalculado desde la toma real" se aplica cuando el usuario acepta reacomodar, no automáticamente en cada confirmación.
- Registrar una toma tardía con su hora real se interpreta como el caso "excepción" fuera del rango de 15 minutos.
