using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Un pastillero de cajitas: tiene de 1 a 4 momentos por día y 7 días (semanal) o 1 (diario).
/// Se arma un casillero por cada combinación de día y momento. La forma (momentos y modalidad)
/// solo se puede cambiar con el pastillero vacío; el diseño y las horas, siempre.
/// </summary>
public class Pastillero
{
    public const int MinimoMomentos = 1;
    public const int MaximoMomentos = 4;

    private readonly List<Momento> _momentos = new();
    private readonly List<Casillero> _casilleros = new();

    public Guid Id { get; private set; }
    public string Nombre { get; private set; }
    public DisenoPastillero Diseno { get; private set; }
    public ModalidadPastillero Modalidad { get; private set; }
    public IReadOnlyList<Momento> Momentos => _momentos;
    public IReadOnlyList<Casillero> Casilleros => _casilleros;

    /// <summary>Indica si algún casillero tiene medicamentos cargados.</summary>
    public bool TieneMedicamentos => _casilleros.Any(c => c.Medicamentos.Count > 0);

    public Pastillero(string nombre, DisenoPastillero diseno, ModalidadPastillero modalidad, IEnumerable<Momento> momentos)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DatoInvalidoException("El nombre del pastillero es obligatorio.");

        if (momentos is null)
            throw new DatoInvalidoException($"El pastillero tiene que tener entre {MinimoMomentos} y {MaximoMomentos} momentos por día.");

        var listaMomentos = momentos.ToList();
        ValidarMomentos(listaMomentos);

        Id = Guid.NewGuid();
        Nombre = nombre.Trim();
        Diseno = diseno;
        Modalidad = modalidad;
        ReemplazarMomentos(listaMomentos);

        ArmarCasilleros();
    }

    private Pastillero()
    {
        Nombre = null!;
    }

    /// <summary>
    /// Cambia el diseño. Se permite aunque haya medicamentos: solo cambia cómo se dibuja.
    /// </summary>
    public void CambiarDiseno(DisenoPastillero nuevoDiseno)
    {
        Diseno = nuevoDiseno;
    }

    /// <summary>
    /// Cambia la hora de un momento. Se permite aunque haya medicamentos: la grilla no cambia.
    /// Todos los casilleros de ese momento apuntan al mismo objeto, así que el cambio vale para todos los días.
    /// </summary>
    /// <exception cref="DatoInvalidoException">Si el pastillero no tiene ese momento.</exception>
    public void CambiarHora(MomentoDia identificador, TimeOnly nuevaHora)
    {
        var momento = _momentos.FirstOrDefault(m => m.Identificador == identificador)
            ?? throw new DatoInvalidoException("El pastillero no tiene ese momento del día.");

        momento.CambiarHora(nuevaHora);
    }

    /// <summary>
    /// Agrega un momento del día y vuelve a armar los casilleros.
    /// </summary>
    /// <exception cref="DatoInvalidoException">Si el momento está repetido o se supera el máximo.</exception>
    /// <exception cref="PastilleroConMedicamentosException">Si hay medicamentos cargados.</exception>
    public void AgregarMomento(Momento momento)
    {
        if (momento is null)
            throw new DatoInvalidoException("Hay un momento del día vacío.");

        // Primero se valida todo y recién después se modifica: si algo falla, el pastillero queda como estaba.
        var nuevaLista = _momentos.Append(momento).ToList();
        ValidarMomentos(nuevaLista);
        ValidarQueNoTengaMedicamentos();

        ReemplazarMomentos(nuevaLista);
        ArmarCasilleros();
    }

    /// <summary>
    /// Quita un momento del día y vuelve a armar los casilleros.
    /// </summary>
    /// <exception cref="DatoInvalidoException">Si el momento no existe o es el único.</exception>
    /// <exception cref="PastilleroConMedicamentosException">Si hay medicamentos cargados.</exception>
    public void QuitarMomento(MomentoDia identificador)
    {
        if (_momentos.All(m => m.Identificador != identificador))
            throw new DatoInvalidoException("El pastillero no tiene ese momento del día.");

        var nuevaLista = _momentos.Where(m => m.Identificador != identificador).ToList();
        ValidarMomentos(nuevaLista);
        ValidarQueNoTengaMedicamentos();

        ReemplazarMomentos(nuevaLista);
        ArmarCasilleros();
    }

    /// <summary>
    /// Cambia entre semanal y diario y vuelve a armar los casilleros.
    /// Si la modalidad es la misma no hace nada.
    /// </summary>
    /// <exception cref="PastilleroConMedicamentosException">Si hay medicamentos cargados.</exception>
    public void CambiarModalidad(ModalidadPastillero nuevaModalidad)
    {
        if (nuevaModalidad == Modalidad)
            return;

        ValidarQueNoTengaMedicamentos();

        Modalidad = nuevaModalidad;
        ArmarCasilleros();
    }

    // Reglas de los momentos: de 1 a 4, ninguno vacío y ninguno repetido.
    // La usan el constructor y los métodos que cambian la forma, así la regla está en un solo lugar.
    private static void ValidarMomentos(List<Momento> momentos)
    {
        if (momentos.Count < MinimoMomentos || momentos.Count > MaximoMomentos)
            throw new DatoInvalidoException($"El pastillero tiene que tener entre {MinimoMomentos} y {MaximoMomentos} momentos por día.");

        if (momentos.Any(m => m is null))
            throw new DatoInvalidoException("Hay un momento del día vacío.");

        if (momentos.Select(m => m.Identificador).Distinct().Count() != momentos.Count)
            throw new DatoInvalidoException("No se puede repetir un momento del día en el mismo pastillero.");
    }

    private void ValidarQueNoTengaMedicamentos()
    {
        if (TieneMedicamentos)
            throw new PastilleroConMedicamentosException();
    }

    // Guarda copias de los momentos, ordenadas de la mañana a la noche.
    // Se copian para que cambiar la hora en este pastillero no afecte a otro que haya recibido el mismo objeto.
    private void ReemplazarMomentos(IEnumerable<Momento> momentos)
    {
        var copias = momentos
            .OrderBy(m => m.Identificador)
            .Select(m => new Momento(m.Identificador, m.HoraConfigurada, Id))
            .ToList();

        _momentos.Clear();
        _momentos.AddRange(copias);
    }

    // Crea un casillero por cada día y momento. En el diario hay un solo "día" (null = todos los días).
    // Antes descarta los casilleros anteriores, porque se llama cada vez que cambia la forma.
    private void ArmarCasilleros()
    {
        _casilleros.Clear();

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
