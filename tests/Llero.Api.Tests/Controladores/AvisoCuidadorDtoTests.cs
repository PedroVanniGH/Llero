using Llero.Api.Controladores.Dtos;
using Llero.Dominio.Entidades;

namespace Llero.Api.Tests.Controladores;

public class AvisoCuidadorDtoTests
{
    [Fact]
    public void Desde_CopiaElPerfilYLaToma()
    {
        var perfil = Perfil.CrearPropio("usuario-paciente", "Rosa");
        var medicamento = new Medicamento(
            perfil.Id,
            TipoMedicamento.Pastilla,
            "Enalapril",
            "10 mg",
            "#FFFFFF",
            FormaMedicamento.Redonda,
            intervaloHoras: null,
            tomasPorJornada: null,
            new[] { DayOfWeek.Monday },
            new DateOnly(2026, 10, 1),
            fechaFin: null,
            stock: 30,
            umbralReposicion: 5,
            "");
        var programada = new DateTime(2026, 10, 5, 11, 0, 0, DateTimeKind.Utc);
        var toma = new Toma(medicamento, programada, new DateOnly(2026, 10, 5), ParteDelDia.Manana, 1);
        toma.MarcarSinConfirmar();

        var dto = AvisoCuidadorDto.Desde(perfil, toma);

        Assert.Equal(perfil.Id, dto.PerfilId);
        Assert.Equal("Rosa", dto.NombrePerfil);
        Assert.Equal(toma.Id, dto.Toma.Id);
        Assert.Equal(EstadoToma.SinConfirmar, dto.Toma.Estado);
    }
}
