using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Una toma con los datos del medicamento que necesita la App para programar la alarma y dibujarla
/// sin pedir nada más. Las fechas van en UTC: la App las pasa a la hora del celular para mostrarlas.
/// </summary>
public record TomaDto(
    Guid Id,
    Guid MedicamentoId,
    string NombreMedicamento,
    string Dosis,
    string Color,
    FormaMedicamento Forma,
    DateOnly Jornada,
    ParteDelDia ParteDelDia,
    int NumeroDeToma,
    DateTime FechaHoraProgramada,
    EstadoToma Estado,
    DateTime? FechaHoraRespuesta,
    DateTime? FechaHoraReal,
    int VecesQueVolvioASonar)
{
    /// <summary>Arma el DTO. La toma tiene que venir con su medicamento cargado.</summary>
    public static TomaDto Desde(Toma toma)
    {
        var medicamento = toma.Medicamento;

        return new TomaDto(
            toma.Id,
            toma.MedicamentoId,
            medicamento.Nombre,
            medicamento.Dosis,
            medicamento.Color,
            medicamento.Forma,
            toma.Jornada,
            toma.ParteDelDia,
            toma.NumeroDeToma,
            toma.FechaHoraProgramada,
            toma.Estado,
            toma.FechaHoraRespuesta,
            toma.FechaHoraReal,
            toma.VecesQueVolvioASonar);
    }
}
