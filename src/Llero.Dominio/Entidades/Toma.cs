using Llero.Dominio.Excepciones;
using Llero.Dominio.Reglas;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Una toma programada de un medicamento y la respuesta del paciente.
/// Su estado solo cambia mediante <see cref="Confirmar"/>, que aplica las reglas de negocio.
/// </summary>
public class Toma
{
    public Medicamento Medicamento { get; private set; }
    public DateTime FechaHoraProgramada { get; private set; }
    public EstadoToma Estado { get; private set; }
    public DateTime? FechaHoraRespuesta { get; private set; }

    /// <summary>Cuántas veces volvió a sonar porque el paciente eligió "Ahora la tomo".</summary>
    public int VecesQueVolvioASonar { get; private set; }

    public Toma(Medicamento medicamento, DateTime fechaHoraProgramada)
    {
        Medicamento = medicamento ?? throw new DatoInvalidoException("La toma tiene que estar asociada a un medicamento.");
        FechaHoraProgramada = fechaHoraProgramada;
        Estado = EstadoToma.Pendiente;
        FechaHoraRespuesta = null;
        VecesQueVolvioASonar = 0;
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
            DescontarStock();
            avisoReposicion = ReglasConfirmacionToma.StockLlegoAlUmbral(Medicamento.Stock, Medicamento.UmbralReposicion);
        }

        if (nuevoEstado == EstadoToma.Pospuesta)
        {
            VecesQueVolvioASonar++;
        }

        Estado = nuevoEstado;
        FechaHoraRespuesta = ahora;

        return avisoReposicion;
    }

    // Descuenta una unidad del medicamento. Lanza StockInsuficienteException si no queda stock.
    private void DescontarStock()
    {
        Medicamento.DescontarStock();
    }
}
