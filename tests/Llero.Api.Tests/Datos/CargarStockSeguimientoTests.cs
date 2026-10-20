using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class CargarStockSeguimientoTests
{
    [Fact]
    public void CargarStock_EFConservaElOriginalYMarcaSoloStockParaActualizar()
    {
        using var contexto = CrearContexto();
        var medicamento = CrearMedicamento();
        contexto.Attach(medicamento);

        medicamento.CargarStock(5);
        contexto.ChangeTracker.DetectChanges();

        var entrada = contexto.Entry(medicamento);
        var stock = entrada.Property(m => m.Stock);
        Assert.Equal(10, stock.OriginalValue);
        Assert.Equal(15, stock.CurrentValue);
        Assert.True(stock.Metadata.IsConcurrencyToken);
        Assert.Equal(nameof(Medicamento.Stock), Assert.Single(entrada.Properties, p => p.IsModified).Metadata.Name);
    }

    [Fact]
    public void CargarStock_DatoInvalido_NoDejaCambiosParaGuardar()
    {
        using var contexto = CrearContexto();
        var medicamento = CrearMedicamento();
        contexto.Attach(medicamento);

        Assert.Throws<DatoInvalidoException>(() => medicamento.CargarStock(-1));
        contexto.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Unchanged, contexto.Entry(medicamento).State);
    }

    private static ContextoAplicacion CrearContexto() => new(
        new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test").Options);

    private static Medicamento CrearMedicamento() => new(
        Guid.NewGuid(), TipoMedicamento.Pastilla, "Nombre", "1 unidad", "#AABBCC", FormaMedicamento.Redonda,
        null, null, [DayOfWeek.Monday], new DateOnly(2026, 10, 1), null, 10, 2, "Indicaciones");
}
