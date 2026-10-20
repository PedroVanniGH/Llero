using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class MedicamentoConfiguracionTests
{
    [Fact]
    public void Modelo_ConfiguraMedicamentoDiasYTablaIntermedia()
    {
        using var contexto = CrearContexto();

        var medicamento = contexto.Model.FindEntityType(typeof(Medicamento));
        var asignacion = contexto.Model.FindEntityType("CasilleroMedicamento");

        Assert.NotNull(medicamento);
        Assert.NotNull(asignacion);
        Assert.Equal("Medicamentos", medicamento.GetTableName());
        Assert.Equal("CasilleroMedicamentos", asignacion.GetTableName());

        var claveMedicamento = medicamento.FindPrimaryKey();
        Assert.NotNull(claveMedicamento);
        Assert.Equal(nameof(Medicamento.Id), Assert.Single(claveMedicamento.Properties).Name);

        var dias = medicamento.FindProperty(nameof(Medicamento.DiasDeLaSemana));
        Assert.NotNull(dias);
        Assert.Equal(typeof(string[]), dias.GetTypeMapping().Converter?.ProviderClrType);
        Assert.Equal("text[]", dias.GetColumnType());

        var claveAsignacion = asignacion.FindPrimaryKey();
        Assert.NotNull(claveAsignacion);
        Assert.Equal(
            new[] { "CasilleroId", "MedicamentoId" },
            claveAsignacion.Properties.Select(propiedad => propiedad.Name));

        var relacionCasillero = asignacion.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Casillero));
        var relacionMedicamento = asignacion.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Medicamento));

        Assert.Equal(DeleteBehavior.Cascade, relacionCasillero.DeleteBehavior);
        Assert.Equal(DeleteBehavior.Restrict, relacionMedicamento.DeleteBehavior);
    }

    [Fact]
    public void Modelo_ElMedicamentoPerteneceAUnPerfil()
    {
        using var contexto = CrearContexto();

        var medicamento = contexto.Model.FindEntityType(typeof(Medicamento))!;

        var relacion = medicamento.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Perfil));

        Assert.Equal(nameof(Medicamento.PerfilId), Assert.Single(relacion.Properties).Name);
        Assert.True(relacion.IsRequired);
        Assert.Equal(DeleteBehavior.Cascade, relacion.DeleteBehavior);
    }

    [Fact]
    public void Modelo_StockEsTokenDeConcurrenciaParaNoPerderCargasNiDescuentos()
    {
        using var contexto = CrearContexto();

        var stock = contexto.Model.FindEntityType(typeof(Medicamento))!
            .FindProperty(nameof(Medicamento.Stock))!;

        Assert.True(stock.IsConcurrencyToken);
    }

    [Fact]
    public void Modelo_BajaProtegeEscriturasPreviasYNoFiltraElHistorialGlobalmente()
    {
        using var contexto = CrearContexto();
        var entidad = contexto.Model.FindEntityType(typeof(Medicamento))!;

        Assert.True(entidad.FindProperty(nameof(Medicamento.EstaDeBaja))!.IsConcurrencyToken);
        Assert.False(contexto.Database.HasPendingModelChanges());
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
