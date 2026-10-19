using Llero.Api.Controladores.Dtos;
using Llero.Dominio.Entidades;

namespace Llero.Api.Tests.Controladores;

public class TomaDtoTests
{
    private static readonly DateTime Programada = new(2026, 10, 5, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Lunes = new(2026, 10, 5);

    private static Medicamento CrearMedicamento()
    {
        return new Medicamento(
            Guid.NewGuid(),
            TipoMedicamento.Capsula,
            "Amoxicilina",
            "500 mg",
            "#FFFFFF",
            FormaMedicamento.Capsula,
            intervaloHoras: 6,
            tomasPorJornada: 4,
            new[] { DayOfWeek.Monday },
            new DateOnly(2026, 10, 1),
            fechaFin: null,
            stock: 20,
            umbralReposicion: 4,
            "Cada 6 horas");
    }

    [Fact]
    public void Desde_CopiaLaTomaYLosDatosDelMedicamento()
    {
        var medicamento = CrearMedicamento();
        var toma = new Toma(medicamento, Programada, Lunes, ParteDelDia.Mediodia, 2);

        var dto = TomaDto.Desde(toma);

        Assert.Equal(toma.Id, dto.Id);
        Assert.Equal(medicamento.Id, dto.MedicamentoId);
        Assert.Equal("Amoxicilina", dto.NombreMedicamento);
        Assert.Equal("500 mg", dto.Dosis);
        Assert.Equal("#FFFFFF", dto.Color);
        Assert.Equal(FormaMedicamento.Capsula, dto.Forma);
        Assert.Equal(Lunes, dto.Jornada);
        Assert.Equal(ParteDelDia.Mediodia, dto.ParteDelDia);
        Assert.Equal(2, dto.NumeroDeToma);
        Assert.Equal(Programada, dto.FechaHoraProgramada);
        Assert.Equal(EstadoToma.Pendiente, dto.Estado);
        Assert.Null(dto.FechaHoraRespuesta);
        Assert.Null(dto.FechaHoraReal);
        Assert.Equal(0, dto.VecesQueVolvioASonar);
    }

    [Fact]
    public void Desde_TomaTardia_IncluyeLaHoraReal()
    {
        var toma = new Toma(CrearMedicamento(), Programada, Lunes, ParteDelDia.Mediodia, 1);
        var horaReal = Programada.AddHours(2);
        toma.RegistrarTomaTardia(horaReal, horaReal.AddMinutes(5));

        var dto = TomaDto.Desde(toma);

        Assert.Equal(EstadoToma.Tomada, dto.Estado);
        Assert.Equal(horaReal, dto.FechaHoraReal);
        Assert.Equal(horaReal.AddMinutes(5), dto.FechaHoraRespuesta);
    }
}
