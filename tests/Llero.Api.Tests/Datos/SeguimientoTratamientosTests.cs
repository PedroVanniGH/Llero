using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class SeguimientoTratamientosTests
{
    [Fact]
    public void AgregarMedicamento_RegistraRelacionSinCrearOtroMedicamento()
    {
        using var contexto = CrearContexto();
        var pastillero = CrearPastillero();
        var medicamento = CrearMedicamento(pastillero.PerfilId);
        contexto.Attach(pastillero);
        contexto.Attach(medicamento);

        pastillero.AgregarMedicamento(null, ParteDelDia.Manana, medicamento);
        contexto.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Unchanged, contexto.Entry(medicamento).State);
        Assert.Contains(contexto.ChangeTracker.Entries(), entrada =>
            entrada.Metadata.Name == "CasilleroMedicamento" && entrada.State == EntityState.Added);
    }

    [Fact]
    public void QuitarMedicamento_BorraSoloLaRelacionYConservaElStock()
    {
        using var contexto = CrearContexto();
        var pastillero = CrearPastillero();
        var medicamento = CrearMedicamento(pastillero.PerfilId);
        pastillero.AgregarMedicamento(null, ParteDelDia.Manana, medicamento);
        contexto.Attach(pastillero);

        pastillero.Casilleros[0].QuitarMedicamento(medicamento);
        contexto.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Unchanged, contexto.Entry(medicamento).State);
        Assert.Equal(10, medicamento.Stock);
        Assert.Contains(contexto.ChangeTracker.Entries(), entrada =>
            entrada.Metadata.Name == "CasilleroMedicamento" && entrada.State == EntityState.Deleted);
    }

    [Fact]
    public void CambiarModalidad_ReemplazaLosCasillerosSinRecrearLosMomentos()
    {
        using var contexto = CrearContexto();
        var pastillero = CrearPastillero();
        var anterior = pastillero.Casilleros[0];
        contexto.Attach(pastillero);

        pastillero.CambiarModalidad(ModalidadPastillero.Semanal);
        contexto.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Deleted, contexto.Entry(anterior).State);
        Assert.All(pastillero.Casilleros, c => Assert.Equal(EntityState.Added, contexto.Entry(c).State));
        Assert.All(pastillero.Momentos, m => Assert.Equal(EntityState.Unchanged, contexto.Entry(m).State));
        Assert.Equal(7, pastillero.Casilleros.Count);
    }

    private static ContextoAplicacion CrearContexto() => new(
        new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test").Options);

    private static Pastillero CrearPastillero() => new(
        Guid.NewGuid(), "Prueba", DisenoPastillero.Tiras, ModalidadPastillero.Diario,
        new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new(8, 0) });

    private static Medicamento CrearMedicamento(Guid perfilId) => new(
        perfilId, TipoMedicamento.Pastilla, "Prueba", "1 unidad", "#AABBCC", FormaMedicamento.Redonda,
        null, null, [DayOfWeek.Monday], new DateOnly(2026, 10, 20), null, 10, 2, "");
}
