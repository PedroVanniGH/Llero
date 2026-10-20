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

    /// <summary>El perfil (paciente) dueño del medicamento y de su stock, esté o no en alguna cajita.</summary>
    public Guid PerfilId { get; private set; }

    public TipoMedicamento Tipo { get; private set; }
    public string Nombre { get; private set; }
    public string Dosis { get; private set; }
    public string Color { get; private set; }
    public FormaMedicamento Forma { get; private set; }

    /// <summary>
    /// Cada cuántas horas se toma. Es null si se toma a hora fija, en el momento del día del casillero.
    /// </summary>
    public int? IntervaloHoras { get; private set; }

    /// <summary>
    /// Cuántas veces se toma en cada jornada cuando es cada X horas (la primera, a la hora del momento
    /// del casillero). Es null si se toma a hora fija.
    /// </summary>
    public int? TomasPorJornada { get; private set; }

    /// <summary>Indica si se toma cada cierta cantidad de horas en vez de a hora fija.</summary>
    public bool EsCadaXHoras => IntervaloHoras is not null;

    /// <summary>Se expone como solo lectura para que nadie la modifique desde afuera.</summary>
    public IReadOnlyCollection<DayOfWeek> DiasDeLaSemana => _diasDeLaSemana;

    public DateOnly FechaInicio { get; private set; }
    public DateOnly? FechaFin { get; private set; }
    public int Stock { get; private set; }
    public bool EstaDeBaja { get; private set; }
    public int UmbralReposicion { get; private set; }
    public string Indicaciones { get; private set; }

    public Medicamento(
        Guid perfilId,
        TipoMedicamento tipo,
        string nombre,
        string dosis,
        string color,
        FormaMedicamento forma,
        int? intervaloHoras,
        int? tomasPorJornada,
        IEnumerable<DayOfWeek> diasDeLaSemana,
        DateOnly fechaInicio,
        DateOnly? fechaFin,
        int stock,
        int umbralReposicion,
        string indicaciones)
    {
        if (perfilId == Guid.Empty)
            throw new DatoInvalidoException("El medicamento tiene que pertenecer a un perfil.");

        ValidarDatosEditables(nombre, dosis, color, forma, umbralReposicion, indicaciones);

        var dias = ValidarProgramacion(intervaloHoras, tomasPorJornada, diasDeLaSemana, fechaInicio, fechaFin);

        if (stock < 0)
            throw new DatoInvalidoException("El stock no puede ser negativo.");

        Id = Guid.NewGuid();
        PerfilId = perfilId;
        Tipo = tipo;
        Nombre = nombre.Trim();
        Dosis = dosis.Trim();
        Color = color.ToUpperInvariant();
        Forma = forma;
        IntervaloHoras = intervaloHoras;
        TomasPorJornada = tomasPorJornada;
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
    /// Edita los datos descriptivos y el umbral de aviso. Conserva la identidad, el dueño,
    /// el stock y la programación del tratamiento. Primero valida todo: si falla algún dato,
    /// ninguna propiedad cambia.
    /// </summary>
    public void Modificar(
        string nombre,
        string dosis,
        string color,
        FormaMedicamento forma,
        int umbralReposicion,
        string? indicaciones)
    {
        VerificarQueEsteActivo();
        ValidarDatosEditables(nombre, dosis, color, forma, umbralReposicion, indicaciones);

        Nombre = nombre.Trim();
        Dosis = dosis.Trim();
        Color = color.ToUpperInvariant();
        Forma = forma;
        UmbralReposicion = umbralReposicion;
        Indicaciones = indicaciones?.Trim() ?? string.Empty;
    }

    // El constructor y Modificar comparten las mismas reglas para estos datos.
    private static void ValidarDatosEditables(
        string nombre,
        string dosis,
        string color,
        FormaMedicamento forma,
        int umbralReposicion,
        string? indicaciones)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DatoInvalidoException("El nombre del medicamento es obligatorio.");

        if (nombre.Length > 200)
            throw new DatoInvalidoException("El nombre no puede superar los 200 caracteres.");

        if (string.IsNullOrWhiteSpace(dosis))
            throw new DatoInvalidoException("La dosis es obligatoria.");

        if (dosis.Length > 100)
            throw new DatoInvalidoException("La dosis no puede superar los 100 caracteres.");

        if (color is null || color.Length != 7 || !FormatoColor.IsMatch(color))
            throw new DatoInvalidoException("El color tiene que tener el formato #RRGGBB (por ejemplo, #FF8800).");

        if (!Enum.IsDefined(forma))
            throw new DatoInvalidoException("La forma del medicamento no es válida.");

        if (umbralReposicion < 0)
            throw new DatoInvalidoException("El umbral de reposición no puede ser negativo.");

        if (indicaciones?.Length > 1000)
            throw new DatoInvalidoException("Las indicaciones no pueden superar los 1000 caracteres.");
    }

    /// <summary>
    /// Indica si el tratamiento está vigente en esa fecha: entre la fecha de inicio y la de fin (si tiene).
    /// No mira el día de la semana: el día lo decide la cajita donde el usuario puso el medicamento.
    /// </summary>
    public bool EstaVigenteEl(DateOnly fecha)
    {
        if (EstaDeBaja)
            return false;

        if (fecha < FechaInicio)
            return false;

        if (FechaFin != null && fecha > FechaFin)
            return false;

        // Pasó todos los controles.
        return true;
    }

    /// <summary>
    /// Indica si ese día está entre los días configurados del medicamento. Sirve para avisarle
    /// al usuario cuando lo pone en una cajita de otro día; no impide ponerlo.
    /// </summary>
    public bool SeTomaLos(DayOfWeek dia)
    {
        return _diasDeLaSemana.Contains(dia);
    }

    /// <summary>Agrega unidades al stock disponible. Una carga inválida no modifica el stock.</summary>
    public void CargarStock(int cantidad)
    {
        VerificarQueEsteActivo();
        if (cantidad <= 0)
            throw new DatoInvalidoException("La cantidad a cargar tiene que ser mayor que cero.");

        // Se comprueba antes de sumar para que int no desborde y produzca un stock negativo.
        if (cantidad > int.MaxValue - Stock)
            throw new DatoInvalidoException("La carga supera la cantidad máxima de unidades permitida.");

        Stock += cantidad;
    }

    /// <summary>Conserva el medicamento para el historial, pero deja de estar disponible para tratamientos.</summary>
    public void DarDeBaja() => EstaDeBaja = true;

    /// <summary>Cambia la programación tras validar todos los datos, sin tocar identidad ni stock.</summary>
    public void ModificarProgramacion(int? intervaloHoras, int? tomasPorJornada,
        IEnumerable<DayOfWeek> diasDeLaSemana, DateOnly fechaInicio, DateOnly? fechaFin)
    {
        VerificarQueEsteActivo();
        var dias = ValidarProgramacion(intervaloHoras, tomasPorJornada, diasDeLaSemana, fechaInicio, fechaFin);
        IntervaloHoras = intervaloHoras;
        TomasPorJornada = tomasPorJornada;
        _diasDeLaSemana = dias;
        FechaInicio = fechaInicio;
        FechaFin = fechaFin;
    }

    public void VerificarQueEsteActivo()
    {
        if (EstaDeBaja)
            throw new MedicamentoDeBajaException();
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

    private static HashSet<DayOfWeek> ValidarProgramacion(int? intervaloHoras, int? tomasPorJornada,
        IEnumerable<DayOfWeek> diasDeLaSemana, DateOnly fechaInicio, DateOnly? fechaFin)
    {
        // Sin intervalo (null) se toma a hora fija; con intervalo, tiene que ser razonable.
        if (intervaloHoras is < 1 or > 24)
            throw new DatoInvalidoException("Si el medicamento se toma cada X horas, el intervalo tiene que estar entre 1 y 24 horas.");

        if (intervaloHoras is null && tomasPorJornada is not null)
            throw new DatoInvalidoException("Un medicamento a hora fija no lleva cantidad de tomas por jornada: eso es solo para los que se toman cada X horas.");

        if (intervaloHoras is not null && tomasPorJornada is null or < 1)
            throw new DatoInvalidoException("Si el medicamento se toma cada X horas, tenés que indicar cuántas veces se toma por jornada.");

        // Si alguno es null (hora fija), la multiplicación da null y "null > 24" da false: no lanza.
        if ((long?)intervaloHoras * tomasPorJornada > 24)
            throw new DatoInvalidoException($"Con {tomasPorJornada} tomas cada {intervaloHoras} horas te pasás de un día. Bajá la cantidad de tomas o el intervalo.");

        if (diasDeLaSemana is null)
            throw new DatoInvalidoException("Tenés que elegir al menos un día de la semana.");

        var dias = new HashSet<DayOfWeek>(diasDeLaSemana);
        if (dias.Count == 0)
            throw new DatoInvalidoException("Tenés que elegir al menos un día de la semana.");

        if (fechaFin is not null && fechaFin < fechaInicio)
            throw new DatoInvalidoException("La fecha de fin no puede ser anterior a la fecha de inicio.");

        if (dias.Any(dia => !Enum.IsDefined(dia)))
            throw new DatoInvalidoException("Hay un día de la semana inválido.");

        if (fechaFin is not null && fechaFin < fechaInicio)
            throw new DatoInvalidoException("La fecha de fin no puede ser anterior a la fecha de inicio.");

        return dias;
    }
}
