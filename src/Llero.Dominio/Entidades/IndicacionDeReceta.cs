using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Un renglón de una <see cref="Receta"/>: qué medicamento indicó el profesional, en qué dosis y con qué horario.
/// Es lo que dijo el profesional, así que no cambia nunca (record inmutable). No es un <see cref="Medicamento"/>
/// porque le faltan los datos que solo sabe el paciente: el stock que compró, el color y la forma de la pastilla.
/// El nombre, la dosis y el horario se validan con las mismas reglas de Medicamento, sin copiarlas.
/// </summary>
public record IndicacionDeReceta
{
    private HashSet<ParteDelDia> _partes = new();
    private HashSet<DayOfWeek> _dias = new();

    public Guid Id { get; private set; }
    public TipoMedicamento Tipo { get; private set; }
    public string NombreMedicamento { get; private set; }
    public string Dosis { get; private set; }

    /// <summary>
    /// A hora fija: las partes del día en que se toma (una o más). Cada X horas: una sola, la de la primera
    /// toma de cada día. Son las cajitas en las que se ubica al aplicar la receta.
    /// </summary>
    public IReadOnlyCollection<ParteDelDia> Partes => _partes;

    /// <summary>Cada cuántas horas; null si es a hora fija.</summary>
    public int? IntervaloHoras { get; private set; }

    /// <summary>Cuántas veces por día cuando es cada X horas; null si es a hora fija.</summary>
    public int? TomasPorJornada { get; private set; }

    public IReadOnlyCollection<DayOfWeek> Dias => _dias;
    public DateOnly FechaInicio { get; private set; }
    public DateOnly? FechaFin { get; private set; }
    public string Indicaciones { get; private set; }

    public bool EsCadaXHoras => IntervaloHoras is not null;

    /// <exception cref="DatoInvalidoException">Si algún dato no cumple las reglas de un medicamento o de las partes del día.</exception>
    public IndicacionDeReceta(
        TipoMedicamento tipo,
        string nombreMedicamento,
        string dosis,
        IEnumerable<ParteDelDia> partes,
        int? intervaloHoras,
        int? tomasPorJornada,
        IEnumerable<DayOfWeek> dias,
        DateOnly fechaInicio,
        DateOnly? fechaFin,
        string? indicaciones)
    {
        if (!Enum.IsDefined(tipo))
            throw new DatoInvalidoException("El tipo de medicamento no es válido.");

        // Las mismas reglas que un medicamento cargado por el paciente.
        Medicamento.ValidarDescripcion(nombreMedicamento, dosis, indicaciones);
        var diasValidados = Medicamento.ValidarProgramacion(intervaloHoras, tomasPorJornada, dias, fechaInicio, fechaFin);

        var partesValidadas = ValidarPartes(partes, esCadaXHoras: intervaloHoras is not null);

        Id = Guid.NewGuid();
        Tipo = tipo;
        NombreMedicamento = nombreMedicamento.Trim();
        Dosis = dosis.Trim();
        _partes = partesValidadas;
        IntervaloHoras = intervaloHoras;
        TomasPorJornada = tomasPorJornada;
        _dias = diasValidados;
        FechaInicio = fechaInicio;
        FechaFin = fechaFin;
        Indicaciones = indicaciones?.Trim() ?? string.Empty;
    }

    private IndicacionDeReceta()
    {
        NombreMedicamento = null!;
        Dosis = null!;
        Indicaciones = null!;
    }

    /// <summary>Indica si en esa fecha la indicación ya terminó (pasó su fecha de fin).</summary>
    public bool TerminoAntesDe(DateOnly fecha) => FechaFin is not null && FechaFin < fecha;

    // A hora fija hace falta al menos una parte del día; cada X horas, exactamente una (la de inicio):
    // si fueran dos, el pastillero armaría dos series el mismo día.
    private static HashSet<ParteDelDia> ValidarPartes(IEnumerable<ParteDelDia> partes, bool esCadaXHoras)
    {
        if (partes is null)
            throw new DatoInvalidoException("Indicá en qué momento del día se toma.");

        var conjunto = new HashSet<ParteDelDia>(partes);

        if (conjunto.Any(parte => !Enum.IsDefined(parte)))
            throw new DatoInvalidoException("Hay un momento del día inválido.");

        if (conjunto.Count == 0)
            throw new DatoInvalidoException("Indicá en qué momento del día se toma.");

        if (esCadaXHoras && conjunto.Count != 1)
            throw new DatoInvalidoException("Si se toma cada X horas, indicá un solo momento: el de la primera toma del día.");

        return conjunto;
    }
}
