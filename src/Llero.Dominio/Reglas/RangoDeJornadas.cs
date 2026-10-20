using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Reglas;

/// <summary>
/// Un rango de jornadas (días) para filtrar tomas o el historial, con los dos extremos incluidos.
/// Se valida al crearlo, así un rango que existe siempre es válido. El máximo evita pedidos que
/// carguen (o generen) años de tomas de una vez.
/// </summary>
public class RangoDeJornadas
{
    /// <summary>Cantidad máxima de días de un rango: unos tres meses.</summary>
    public const int MaximoDias = 93;

    public DateOnly Desde { get; }
    public DateOnly Hasta { get; }

    /// <summary>Cuántos días abarca, contando los dos extremos.</summary>
    public int CantidadDeDias => Hasta.DayNumber - Desde.DayNumber + 1;

    /// <exception cref="DatoInvalidoException">Si hasta es anterior a desde o el rango supera <see cref="MaximoDias"/>.</exception>
    public RangoDeJornadas(DateOnly desde, DateOnly hasta)
    {
        if (hasta < desde)
            throw new DatoInvalidoException("La fecha \"hasta\" no puede ser anterior a la fecha \"desde\".");

        if (hasta.DayNumber - desde.DayNumber + 1 > MaximoDias)
            throw new DatoInvalidoException($"Se pueden consultar como mucho {MaximoDias} días a la vez.");

        Desde = desde;
        Hasta = hasta;
    }

    /// <summary>true si la fecha está dentro del rango (los extremos cuentan).</summary>
    public bool Contiene(DateOnly fecha)
    {
        return fecha >= Desde && fecha <= Hasta;
    }
}
