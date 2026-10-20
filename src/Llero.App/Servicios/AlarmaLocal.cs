namespace Llero.App.Servicios;

/// <summary>
/// Una alarma lista para programar en el teléfono: cuándo suena, qué tomas agrupa y qué muestra.
/// </summary>
/// <param name="HoraUtc">Cuándo suena, en UTC.</param>
/// <param name="NumeroDeSonido">1 = primer sonido; 2 = vuelve a sonar porque nadie respondió.</param>
/// <param name="Texto">Los medicamentos, por ejemplo "Enalapril 10 mg · Aspirina 100 mg".</param>
/// <param name="PuedePosponer">false si alguna toma ya se pospuso el máximo de veces: no se ofrece "Ahora la tomo".</param>
/// <param name="MinutosQueSuena">Cuánto suena antes de callarse sola.</param>
public record AlarmaLocal(
    DateTime HoraUtc,
    int NumeroDeSonido,
    IReadOnlyList<Guid> TomaIds,
    string Titulo,
    string Texto,
    bool PuedePosponer,
    int MinutosQueSuena);
