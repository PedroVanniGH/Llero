using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class ModificarMedicamentoSeguimientoTests
{
    [Fact]
    public void Modificar_ObjetoRastreado_MarcaSoloLosDatosEditadosParaActualizar()
    {
        using var contexto = CrearContexto();
        var medicamento = CrearMedicamento();
        contexto.Attach(medicamento);

        medicamento.Modificar("Nuevo nombre", "2 unidades", "#112233", FormaMedicamento.Ovalada,
            5, "Indicaciones nuevas");
        contexto.ChangeTracker.DetectChanges();

        var entrada = contexto.Entry(medicamento);
        Assert.Equal(EntityState.Modified, entrada.State);
        var modificadas = entrada.Properties.Where(p => p.IsModified)
            .Select(p => p.Metadata.Name).OrderBy(nombre => nombre).ToArray();
        var esperadas = new[] { "Nombre", "Dosis", "Color", "Forma", "UmbralReposicion", "Indicaciones" }
            .OrderBy(nombre => nombre).ToArray();
        Assert.Equal(esperadas, modificadas);
    }

    [Fact]
    public void Modificar_DatoInvalido_NoDejaCambiosParaGuardar()
    {
        using var contexto = CrearContexto();
        var medicamento = CrearMedicamento();
        contexto.Attach(medicamento);

        Assert.Throws<DatoInvalidoException>(() => medicamento.Modificar(
            "Nuevo nombre", "2 unidades", "#112233", FormaMedicamento.Ovalada, -1, "Indicaciones nuevas"));
        contexto.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Unchanged, contexto.Entry(medicamento).State);
    }

    private static ContextoAplicacion CrearContexto() => new(
        new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test").Options);

    private static Medicamento CrearMedicamento() => new(
        Guid.NewGuid(), TipoMedicamento.Pastilla, "Nombre", "1 unidad", "#AABBCC", FormaMedicamento.Redonda,
        8, 3, [DayOfWeek.Monday], new DateOnly(2026, 10, 1), null, 10, 2, "Indicaciones");
}
