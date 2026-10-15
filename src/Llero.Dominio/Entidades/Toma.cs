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
    public DateTime FechaHoraProgramada { get; private set; }
    public EstadoToma Estado { get; private set; }
    public DateTime? FechaHoraRespuesta { get; private set; }

    /// <summary>Cuántas veces volvió a sonar porque el paciente eligió "Ahora la tomo".</summary>
    public int VecesQueVolvioASonar { get; private set; }

    public Toma(Medicamento medicamento, DateTime fechaHoraProgramada)
    {
        Medicamento = medicamento ?? throw new DatoInvalidoException("La toma tiene que estar asociada a un medicamento.");
        Id = Guid.NewGuid();
        MedicamentoId = medicamento.Id;
        FechaHoraProgramada = fechaHoraProgramada;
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
