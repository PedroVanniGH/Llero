using Llero.Dominio.Excepciones;
using Llero.Dominio.Reglas;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Una toma programada de un medicamento y la respuesta del paciente.
/// Su estado solo cambia mediante <see cref="Confirmar"/>, que aplica las reglas de negocio.
/// </summary>
public class Toma
{
    public Guid Id { get; private set; }
    public Guid MedicamentoId { get; private set; }
    public Medicamento Medicamento { get; private set; }
    /// <summary>Cuándo suena la toma, en UTC. Para mostrarla, convertir a hora local.</summary>
    public DateTime FechaHoraProgramada { get; private set; }

    /// <summary>
    /// Día del casillero que generó la toma. Puede no coincidir con el día de
    /// <see cref="FechaHoraProgramada"/>: una toma de las 00:00 del martes sigue siendo de la jornada del lunes.
    /// </summary>
    public DateOnly Jornada { get; private set; }

    /// <summary>Momento del casillero que generó la toma (mañana, mediodía, tarde o noche).</summary>
    public ParteDelDia ParteDelDia { get; private set; }

    /// <summary>Posición de la toma dentro de su jornada: 1 en hora fija; de 1 a N en cada X horas.</summary>
    public int NumeroDeToma { get; private set; }

    public EstadoToma Estado { get; private set; }

    /// <summary>Cuándo se registró la respuesta, en UTC.</summary>
    public DateTime? FechaHoraRespuesta { get; private set; }

    /// <summary>
    /// Cuándo la tomó de verdad el paciente, en UTC. Solo tiene valor si la toma está Tomada y se sabe la hora:
    /// al confirmar a tiempo es el momento de la respuesta; en una toma tardía la indica el usuario.
    /// </summary>
    public DateTime? FechaHoraReal { get; private set; }

    /// <summary>
    /// Hora desde la que se cuenta el intervalo hasta la toma siguiente (cada X horas):
    /// la hora real si se sabe; si no (No tomada, Sin confirmar, pendiente), la programada.
    /// </summary>
    public DateTime HoraDeReferencia => FechaHoraReal ?? FechaHoraProgramada;

    /// <summary>
    /// true si es la última toma de una jornada cada X horas. Al responderla, la API reacomoda las jornadas
    /// siguientes para que no se tomen antes de tiempo (diseño §4). En hora fija siempre es false.
    /// </summary>
    public bool EsUltimaDeLaJornada => Medicamento.EsCadaXHoras && NumeroDeToma == Medicamento.TomasPorJornada;

    /// <summary>Cuántas veces volvió a sonar porque el paciente eligió "Ahora la tomo".</summary>
    public int VecesQueVolvioASonar { get; private set; }

    /// <summary>
    /// Crea una toma pendiente de un medicamento.
    /// </summary>
    /// <param name="jornada">Día del casillero que la generó (puede ser anterior al día en que suena).</param>
    /// <param name="parteDelDia">Momento del casillero que la generó.</param>
    /// <param name="numeroDeToma">Posición en la jornada: 1 en hora fija; de 1 a TomasPorJornada en cada X horas.</param>
    /// <exception cref="DatoInvalidoException">Si falta el medicamento o el número de toma está fuera de rango.</exception>
    public Toma(Medicamento medicamento, DateTime fechaHoraProgramada, DateOnly jornada, ParteDelDia parteDelDia, int numeroDeToma)
    {
        Medicamento = medicamento ?? throw new DatoInvalidoException("La toma tiene que estar asociada a un medicamento.");

        // Hora fija: una sola toma por casillero. Cada X horas: tantas como indica el medicamento.
        int maximo = medicamento.TomasPorJornada ?? 1;
        if (numeroDeToma < 1 || numeroDeToma > maximo)
            throw new DatoInvalidoException($"El número de toma tiene que estar entre 1 y {maximo}.");

        Id = Guid.NewGuid();
        MedicamentoId = medicamento.Id;
        FechaHoraProgramada = fechaHoraProgramada;
        Jornada = jornada;
        ParteDelDia = parteDelDia;
        NumeroDeToma = numeroDeToma;
        Estado = EstadoToma.Pendiente;
        FechaHoraRespuesta = null;
        VecesQueVolvioASonar = 0;
    }

    private Toma()
    {
        Medicamento = null!;
    }

    /// <summary>
    /// Registra la respuesta del paciente.
    /// </summary>
    /// <param name="ahora">Momento de la respuesta, en UTC (por ejemplo, <c>DateTime.UtcNow</c>), igual que <see cref="FechaHoraProgramada"/>.</param>
    /// <returns>true si hay que avisar que se reponga el medicamento (el stock quedó en el umbral o menos).</returns>
    /// <exception cref="TransicionDeEstadoInvalidaException">Si no se puede pasar del estado actual al nuevo.</exception>
    /// <exception cref="TomaFueraDeRangoException">Si se marca como tomada fuera de los 15 minutos permitidos.</exception>
    /// <exception cref="StockInsuficienteException">Si se marca como tomada y no queda stock.</exception>
    public bool Confirmar(EstadoToma nuevoEstado, DateTime ahora)
    {
        // Primero se valida todo y recién después se modifica el estado:
        // si algo falla, la toma queda exactamente como estaba.
        ReglasConfirmacionToma.ValidarTransicion(Estado, nuevoEstado, VecesQueVolvioASonar);

        bool avisoReposicion = false;

        if (nuevoEstado == EstadoToma.Tomada)
        {
            ReglasConfirmacionToma.ValidarRango(FechaHoraProgramada, ahora);
            avisoReposicion = DescontarStockYAvisarReposicion();
            // Dentro del rango se toma en el momento en que responde.
            FechaHoraReal = ahora;
        }

        if (nuevoEstado == EstadoToma.Pospuesta)
        {
            VecesQueVolvioASonar++;
        }

        Estado = nuevoEstado;
        FechaHoraRespuesta = ahora;

        return avisoReposicion;
    }

    /// <summary>
    /// Registra que la tomó fuera de los 15 minutos (la "excepción" del rango), con la hora real que indica el usuario.
    /// Vale para tomas que esperan respuesta (Pendiente o Pospuesta) y para corregir un Sin confirmar.
    /// </summary>
    /// <param name="horaReal">Cuándo la tomó, en UTC. No puede ser futura ni anterior a los 15 minutos de tolerancia.</param>
    /// <param name="ahora">Momento en que se registra, en UTC.</param>
    /// <returns>true si hay que avisar que se reponga el medicamento.</returns>
    /// <exception cref="TransicionDeEstadoInvalidaException">Si la toma ya tiene una respuesta definitiva.</exception>
    /// <exception cref="DatoInvalidoException">Si la hora real es futura o demasiado temprana.</exception>
    /// <exception cref="StockInsuficienteException">Si no queda stock.</exception>
    public bool RegistrarTomaTardia(DateTime horaReal, DateTime ahora)
    {
        ReglasConfirmacionToma.ValidarTransicion(Estado, EstadoToma.Tomada, VecesQueVolvioASonar);
        ReglasConfirmacionToma.ValidarHoraReal(FechaHoraProgramada, horaReal, ahora);

        bool avisoReposicion = DescontarStockYAvisarReposicion();

        Estado = EstadoToma.Tomada;
        FechaHoraRespuesta = ahora;
        FechaHoraReal = horaReal;

        return avisoReposicion;
    }

    /// <summary>
    /// Cambia la hora en que va a sonar. Solo se usa al reacomodar una serie cada X horas
    /// (ver <see cref="HorarioCadaXHoras"/>), por eso es internal.
    /// </summary>
    /// <exception cref="TomaYaRespondidaException">Si la toma ya tiene respuesta: lo que pasó no se mueve.</exception>
    internal void Reprogramar(DateTime nuevaFechaHora)
    {
        if (Estado != EstadoToma.Pendiente)
            throw new TomaYaRespondidaException();

        FechaHoraProgramada = nuevaFechaHora;
    }

    /// <summary>
    /// Marca la toma como "Sin confirmar" porque la alarma sonó y nadie respondió.
    /// La llama el sistema (endpoint /revisar-tomas), no el usuario: por eso no registra
    /// fecha de respuesta. Decidir si la toma ya venció le corresponde a quien la llama.
    /// </summary>
    /// <exception cref="TransicionDeEstadoInvalidaException">Si la toma ya tiene una respuesta.</exception>
    public void MarcarSinConfirmar()
    {
        ReglasConfirmacionToma.ValidarMarcarSinConfirmar(Estado);

        Estado = EstadoToma.SinConfirmar;
    }

    /// <summary>
    /// Corrige la toma desde el historial. A diferencia de <see cref="Confirmar"/>, no controla
    /// el rango de 15 minutos, porque la corrección se hace después. Ajusta el stock:
    /// pasar a Tomada descuenta una unidad y pasar de Tomada a NoTomada la devuelve.
    /// </summary>
    /// <param name="ahora">Momento de la corrección, en UTC (por ejemplo, <c>DateTime.UtcNow</c>).</param>
    /// <returns>true si hay que avisar que se reponga el medicamento.</returns>
    /// <exception cref="TransicionDeEstadoInvalidaException">Si la corrección no está permitida.</exception>
    /// <exception cref="StockInsuficienteException">Si se corrige a Tomada y no queda stock.</exception>
    public bool Corregir(EstadoToma nuevoEstado, DateTime ahora)
    {
        // Igual que en Confirmar: primero se valida y después se modifica.
        ReglasConfirmacionToma.ValidarCorreccion(Estado, nuevoEstado);

        bool avisoReposicion = false;

        if (nuevoEstado == EstadoToma.Tomada)
        {
            avisoReposicion = DescontarStockYAvisarReposicion();
        }
        else if (Estado == EstadoToma.Tomada)
        {
            // Estaba marcada como tomada y no se tomó: la unidad vuelve al stock.
            Medicamento.ReponerUnidad();
        }

        // Desde el historial no se sabe a qué hora la tomó: si importa, se usa RegistrarTomaTardia.
        FechaHoraReal = null;

        Estado = nuevoEstado;
        FechaHoraRespuesta = ahora;

        return avisoReposicion;
    }

    // Descuenta una unidad del medicamento y devuelve true si el stock llegó al umbral de reposición.
    // Lanza StockInsuficienteException si no queda stock.
    private bool DescontarStockYAvisarReposicion()
    {
        Medicamento.DescontarStock();
        return ReglasConfirmacionToma.StockLlegoAlUmbral(Medicamento.Stock, Medicamento.UmbralReposicion);
    }
}
