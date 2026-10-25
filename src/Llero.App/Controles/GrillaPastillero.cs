using Llero.Dominio.Entidades;

namespace Llero.App.Controles;

/// <summary>
/// La grilla física de un pastillero personalizado, tal como la devuelve la API: cuántas filas y columnas tiene
/// y en qué lugar (basado en cero) va cada casillero. El control no calcula ni interpreta estas posiciones:
/// solo las dibuja. Los lugares que no tienen casillero son lugares libres.
/// </summary>
public class GrillaPastillero
{
    private readonly Dictionary<(int Fila, int Columna), Casillero> _lugares;

    public int Filas { get; }
    public int Columnas { get; }
    public FormaPastillero Forma { get; }
    public int LugaresLibres { get; }

    public GrillaPastillero(int filas, int columnas, FormaPastillero forma, int lugaresLibres,
        IEnumerable<(Casillero Casillero, int Fila, int Columna)> posiciones)
    {
        Filas = filas;
        Columnas = columnas;
        Forma = forma;
        LugaresLibres = lugaresLibres;
        _lugares = posiciones.ToDictionary(p => (p.Fila, p.Columna), p => p.Casillero);
    }

    /// <summary>El casillero que va en ese lugar, o null si es un lugar libre.</summary>
    public Casillero? CasilleroEn(int fila, int columna) => _lugares.GetValueOrDefault((fila, columna));
}
