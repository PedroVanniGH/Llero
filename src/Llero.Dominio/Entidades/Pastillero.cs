using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Un pastillero de cajitas: tiene de 1 a 4 momentos por día y 7 días (semanal) o 1 (diario).
/// Al crearlo se arma un casillero por cada combinación de día y momento.
/// </summary>
public class Pastillero
{
    public const int MinimoMomentos = 1;
    public const int MaximoMomentos = 4;

    private readonly List<Momento> _momentos;
    private readonly List<Casillero> _casilleros = new();

    public string Nombre { get; private set; }
    public ModalidadPastillero Modalidad { get; private set; }
    public IReadOnlyList<Momento> Momentos => _momentos;
    public IReadOnlyList<Casillero> Casilleros => _casilleros;

    public Pastillero(string nombre, ModalidadPastillero modalidad, IEnumerable<Momento> momentos)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DatoInvalidoException("El nombre del pastillero es obligatorio.");

        if (momentos is null)
            throw new DatoInvalidoException($"El pastillero tiene que tener entre {MinimoMomentos} y {MaximoMomentos} momentos por día.");

        var listaMomentos = momentos.ToList();

        if (listaMomentos.Count < MinimoMomentos || listaMomentos.Count > MaximoMomentos)
            throw new DatoInvalidoException($"El pastillero tiene que tener entre {MinimoMomentos} y {MaximoMomentos} momentos por día.");

        if (listaMomentos.Any(m => m is null))
            throw new DatoInvalidoException("Hay un momento del día vacío.");

        if (listaMomentos.Select(m => m.Identificador).Distinct().Count() != listaMomentos.Count)
            throw new DatoInvalidoException("No se puede repetir un momento del día en el mismo pastillero.");

        Nombre = nombre.Trim();
        Modalidad = modalidad;
        _momentos = listaMomentos;

        ArmarCasilleros();
    }

    // Crea un casillero por cada día y momento. En el diario hay un solo "día" (null = todos los días).
    private void ArmarCasilleros()
    {
        IEnumerable<DayOfWeek?> dias = Modalidad == ModalidadPastillero.Semanal
            ? Enum.GetValues<DayOfWeek>().Select(d => (DayOfWeek?)d)
            : new DayOfWeek?[] { null };

        foreach (var dia in dias)
        {
            foreach (var momento in _momentos)
            {
                _casilleros.Add(new Casillero(momento, dia));
            }
        }
    }
}
