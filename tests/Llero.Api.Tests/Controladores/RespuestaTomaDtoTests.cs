using Llero.Api.Controladores.Dtos;
using Llero.Dominio.Entidades;

namespace Llero.Api.Tests.Controladores;

public class RespuestaTomaDtoTests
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
    public void Desde_CopiaLaTomaElAvisoYLasReprogramadas()
    {
        var medicamento = CrearMedicamento();
        var respondida = new Toma(medicamento, Programada, Lunes, ParteDelDia.Mediodia, 4);
        var siguiente = new Toma(medicamento, Programada.AddHours(18), Lunes.AddDays(1), ParteDelDia.Mediodia, 1);

        var dto = RespuestaTomaDto.Desde(respondida, avisoReposicion: true, [siguiente]);

        Assert.Equal(respondida.Id, dto.Toma.Id);
        Assert.True(dto.AvisoReposicion);
        Assert.Equal(siguiente.Id, Assert.Single(dto.TomasReprogramadas).Id);
    }

    [Fact]
    public void Desde_SinReprogramadas_DevuelveListaVacia()
    {
        var toma = new Toma(CrearMedicamento(), Programada, Lunes, ParteDelDia.Mediodia, 1);

        var dto = RespuestaTomaDto.Desde(toma, avisoReposicion: false, []);

        Assert.False(dto.AvisoReposicion);
        Assert.Empty(dto.TomasReprogramadas);
    }
}
