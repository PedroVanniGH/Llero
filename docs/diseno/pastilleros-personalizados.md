# Distribución de pastilleros personalizados

## Objetivo

Permitir dos formas de crear un pastillero sin cambiar cómo se programan los tratamientos:

1. **Generada por Llero:** la persona solo elige si es diario o semanal y sus momentos. El sistema deduce la grilla.
2. **Personalizada:** la persona describe las filas, columnas y forma de su pastillero físico. El sistema interpreta dónde dibujar cada casillero lógico.

Esta primera versión no usa cámara ni inteligencia artificial. La interpretación es un algoritmo determinista, por lo que se puede probar, explicar y corregir fácilmente.

## Conceptos que no se deben mezclar

- `DisenoPastillero`: estilo gráfico ya existente (`Tiras`, `RectangularIconos`, etc.).
- `ModalidadPastillero`: si el tratamiento se organiza para un día o una semana.
- `DistribucionPastillero`: ubicación física de cada casillero en una grilla.

Cambiar la distribución no cambia medicamentos, días, horarios, tomas, stock ni alarmas. Por eso se permite incluso si el pastillero ya tiene medicamentos.

## Flujo generado por Llero

1. La API crea el pastillero con sus momentos.
2. Si es semanal, Llero genera una columna por día y una fila por momento.
3. Si es diario, genera una fila y una columna por momento.
4. `ObtenerDistribucion` devuelve filas, columnas y la posición de cada `CasilleroId`.

Ejemplos:

| Modalidad | Momentos | Resultado |
|---|---:|---|
| Semanal | 1 | 1 fila × 7 columnas |
| Semanal | 2 | 2 filas × 7 columnas |
| Semanal | 4 | 4 filas × 7 columnas |
| Diario | 3 | 1 fila × 3 columnas |

## Flujo personalizado

1. La persona informa forma, filas y columnas.
2. El dominio valida dimensiones de 1 a 10 y que la capacidad alcance para todos los casilleros.
3. Si la forma es cuadrada, exige lados iguales.
4. El sistema interpreta el acomodo:
   - si entran siete días en las columnas, usa días en columnas;
   - si entran siete días en las filas, usa días en filas;
   - en cualquier otra grilla con capacidad suficiente, recorre día y momento de izquierda a derecha y de arriba abajo.
5. La API devuelve el resultado ya interpretado. Una UI futura no necesita repetir estas reglas: solo dibuja cada `CasilleroId` en su fila y columna.

Ejemplos para un semanal con mañana y noche:

| Descripción física | Interpretación |
|---|---|
| 2 × 7 | días en columnas, momentos en filas |
| 7 × 2 | días en filas, momentos en columnas |
| 4 × 4 | recorrido secuencial; quedan 2 lugares libres |
| 2 × 6 | se rechaza porque 12 lugares no alcanzan para 14 casilleros |

## Cambios posteriores

- Se puede pasar de personalizada a generada sin perder contenido.
- Agregar un momento o pasar de diario a semanal se rechaza si la grilla personalizada queda chica.
- Las reglas anteriores se validan antes de modificar el objeto, por lo que un error no deja cambios parciales.
- Las plantillas guardan y restauran la distribución junto con los momentos y las colocaciones.

## Contrato HTTP

Al crear un pastillero, `distribucionPersonalizada` es opcional:

```json
{
  "nombre": "Pastillero de casa",
  "diseno": "RectangularIconos",
  "modalidad": "Semanal",
  "horas": {
    "Manana": "08:00:00",
    "Noche": "21:00:00"
  },
  "distribucionPersonalizada": {
    "forma": "Rectangular",
    "filas": 2,
    "columnas": 7
  }
}
```

También se puede cambiar después:

- `PUT /api/perfiles/{perfilId}/pastilleros/{pastilleroId}/distribucion/personalizada`
- `DELETE /api/perfiles/{perfilId}/pastilleros/{pastilleroId}/distribucion/personalizada` para volver a la generada.

La respuesta de un pastillero incluye `distribucion` con el tipo, forma, acomodo, dimensiones, capacidad, lugares libres y posiciones.

## Persistencia

La base guarda únicamente la decisión de la persona:

- tipo generado o personalizado;
- forma;
- filas y columnas personalizadas.

Las posiciones se calculan al responder. No se duplican en la base porque se derivan de los casilleros, días y momentos existentes. La migración asigna `Generada` y `Rectangular` a los pastilleros anteriores, por lo que no pierde datos.

## Fuera de alcance de esta versión

- Pantallas para configurar o dibujar la grilla.
- Reconocimiento por cámara.
- Interpretación mediante una API de IA.
- Formas circulares o casilleros irregulares.
- Mover manualmente un único casillero.

Esas opciones pueden agregarse después sin tocar la lógica de tratamientos: tendrán que producir el mismo resultado de posiciones que hoy entrega `DistribucionPastillero`.
