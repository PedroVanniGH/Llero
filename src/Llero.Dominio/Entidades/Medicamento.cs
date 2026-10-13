using System.Text.RegularExpressions;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Un medicamento que el paciente tiene que tomar, con su horario y su stock.
/// Solo se puede crear con datos válidos: el constructor valida todo y las propiedades
/// no se pueden modificar desde afuera.
/// </summary>
public class Medicamento
{
    // Color en formato hexadecimal: # seguido de 6 dígitos hexadecimales (ej.: #FF8800).
    private static readonly Regex FormatoColor = new("^#[0-9A-Fa-f]{6}$");

    // HashSet: no admite días repetidos.
    private HashSet<DayOfWeek> _diasDeLaSemana = new();

    public Guid Id { get; private set; }
    public TipoMedicamento Tipo { get; private set; }
    public string Nombre { get; private set; }
    public string Dosis { get; private set; }
    public string Color { get; private set; }
    public FormaMedicamento Forma { get; private set; }
    public TipoHorario TipoHorario { get; private set; }

    /// <summary>Cada cuántas horas se toma. Solo tiene valor si el horario es CadaXHoras.</summary>
    public int? IntervaloHoras { get; private set; }

    /// <summary>Se expone como solo lectura para que nadie la modifique desde afuera.</summary>
    public IReadOnlyCollection<DayOfWeek> DiasDeLaSemana => _diasDeLaSemana;

    public DateOnly FechaInicio { get; private set; }
    public DateOnly? FechaFin { get; private set; }
    public int Stock { get; private set; }
    public int UmbralReposicion { get; private set; }
    public string Indicaciones { get; private set; }

    public Medicamento(
        TipoMedicamento tipo,
        string nombre,
        string dosis,
        string color,
        FormaMedicamento forma,
        TipoHorario tipoHorario,
        int? intervaloHoras,
        IEnumerable<DayOfWeek> diasDeLaSemana,
        DateOnly fechaInicio,
        DateOnly? fechaFin,
        int stock,
        int umbralReposicion,
        string indicaciones)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DatoInvalidoException("El nombre del medicamento es obligatorio.");

        if (string.IsNullOrWhiteSpace(dosis))
            throw new DatoInvalidoException("La dosis es obligatoria.");

        if (color is null || !FormatoColor.IsMatch(color))
            throw new DatoInvalidoException("El color tiene que tener el formato #RRGGBB (por ejemplo, #FF8800).");

        if (tipoHorario == TipoHorario.CadaXHoras && (intervaloHoras is null || intervaloHoras < 1 || intervaloHoras > 24))
            throw new DatoInvalidoException("Si el medicamento se toma cada X horas, el intervalo tiene que estar entre 1 y 24 horas.");

        if (tipoHorario == TipoHorario.HoraFija && intervaloHoras is not null)
            throw new DatoInvalidoException("Un medicamento con hora fija no lleva intervalo de horas.");

        if (diasDeLaSemana is null)
            throw new DatoInvalidoException("Tenés que elegir al menos un día de la semana.");

        var dias = new HashSet<DayOfWeek>(diasDeLaSemana);
        if (dias.Count == 0)
            throw new DatoInvalidoException("Tenés que elegir al menos un día de la semana.");

        if (fechaFin is not null && fechaFin < fechaInicio)
            throw new DatoInvalidoException("La fecha de fin no puede ser anterior a la fecha de inicio.");

        if (stock < 0)
            throw new DatoInvalidoException("El stock no puede ser negativo.");

        if (umbralReposicion < 0)
            throw new DatoInvalidoException("El umbral de reposición no puede ser negativo.");

        Id = Guid.NewGuid();
        Tipo = tipo;
        Nombre = nombre.Trim();
        Dosis = dosis.Trim();
        Color = color.ToUpperInvariant();
        Forma = forma;
        TipoHorario = tipoHorario;
        IntervaloHoras = intervaloHoras;
        _diasDeLaSemana = dias;
        FechaInicio = fechaInicio;
        FechaFin = fechaFin;
        Stock = stock;
        UmbralReposicion = umbralReposicion;
        Indicaciones = indicaciones?.Trim() ?? string.Empty;
    }

    private Medicamento()
    {
        Nombre = null!;
        Dosis = null!;
        Color = null!;
        Indicaciones = null!;
    }

    /// <summary>
    /// Descuenta una unidad del stock. Es internal: solo lo usa <see cref="Toma"/> al confirmarse
    /// como tomada, así el stock no se puede tocar desde fuera del dominio.
    /// </summary>
    internal void DescontarStock()
    {
        // El stock nunca puede quedar negativo.
        if (Stock == 0)
            throw new StockInsuficienteException(Nombre);

        Stock--;
    }

    /// <summary>
    /// Devuelve una unidad al stock. Es internal: solo lo usa <see cref="Toma"/> cuando se corrige
    /// una toma marcada como tomada que en realidad no se tomó.
    /// </summary>
    internal void ReponerUnidad()
    {
        Stock++;
    }
}
