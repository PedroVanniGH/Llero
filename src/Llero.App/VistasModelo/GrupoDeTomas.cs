using Llero.App.Controles;

namespace Llero.App.VistasModelo;

/// <summary>Las tomas de un mismo día del historial, con el título "Martes 14 de octubre · Hoy".</summary>
public class GrupoDeTomas
{
    public string Titulo { get; }
    public IReadOnlyList<FilaToma> Tomas { get; }

    public GrupoDeTomas(DateOnly jornada, IEnumerable<FilaToma> tomas)
    {
        var fecha = jornada.ToDateTime(TimeOnly.MinValue);
        Titulo = TextosPastillero.FechaLarga(fecha);
        if (jornada == DateOnly.FromDateTime(DateTime.Today))
            Titulo += " · Hoy";

        Tomas = tomas.ToList();
    }
}
