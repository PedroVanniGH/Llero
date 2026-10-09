using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Una cajita del pastillero: corresponde a un día y a un momento, y puede tener varios medicamentos.
/// </summary>
public class Casillero
{
    private readonly List<Medicamento> _medicamentos = new();

    public Momento Momento { get; private set; }

    /// <summary>
    /// Día de la semana del casillero. Es null en los pastilleros diarios,
    /// donde el casillero vale para todos los días.
    /// </summary>
    public DayOfWeek? Dia { get; private set; }

    public IReadOnlyList<Medicamento> Medicamentos => _medicamentos;

    public Casillero(Momento momento, DayOfWeek? dia)
    {
        Momento = momento ?? throw new DatoInvalidoException("El casillero tiene que estar asociado a un momento del día.");
        Dia = dia;
    }

    public void AgregarMedicamento(Medicamento medicamento)
    {
        if (medicamento is null)
            throw new DatoInvalidoException("No se puede agregar un medicamento vacío al casillero.");

        _medicamentos.Add(medicamento);
    }

    public void QuitarMedicamento(Medicamento medicamento)
    {
        if (medicamento is null)
            throw new DatoInvalidoException("No se puede quitar un medicamento vacío del casillero.");

        // Remove devuelve false si el medicamento no estaba en la lista.
        if (!_medicamentos.Remove(medicamento))
            throw new DatoInvalidoException("Ese medicamento no está en este casillero.");
    }
}
