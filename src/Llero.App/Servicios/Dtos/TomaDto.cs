using Llero.Dominio.Entidades;

namespace Llero.App.Servicios.Dtos;

/// <summary>
/// Una toma tal como la manda la API (mismo formato que TomaDto de Llero.Api). Las fechas vienen en UTC:
/// para mostrarlas o programar alarmas se pasan a la hora del celular con <see cref="ProgramadaLocal"/>.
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
    /// <summary>Hora programada en la hora del celular (el JSON puede llegar sin la marca de UTC).</summary>
    public DateTime ProgramadaLocal => DateTime.SpecifyKind(FechaHoraProgramada, DateTimeKind.Utc).ToLocalTime();

    /// <summary>true si todavía espera respuesta (Pendiente o Pospuesta).</summary>
    public bool EsperaRespuesta => Estado is EstadoToma.Pendiente or EstadoToma.Pospuesta;
}
