namespace Llero.Dominio.Reglas;

/// <summary>
/// Un sonido de alarma: a qué hora suena y qué tomas agrupa (todas las que empiezan a sonar a esa hora).
/// </summary>
/// <param name="Hora">En UTC.</param>
/// <param name="TomaIds">Las tomas de esta alarma; la pantalla muestra una fila por cada una.</param>
/// <param name="NumeroDeSonido">1 = primer sonido; 2 = vuelve a sonar porque nadie respondió.</param>
public record AlarmaProgramada(DateTime Hora, IReadOnlyList<Guid> TomaIds, int NumeroDeSonido);
