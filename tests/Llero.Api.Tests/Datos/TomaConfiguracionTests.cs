using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class TomaConfiguracionTests
{
    [Fact]
    public void Modelo_ConfiguraTablaClaveYRelacionConMedicamento()
    {
        using var contexto = CrearContexto();

        var toma = contexto.Model.FindEntityType(typeof(Toma));

        Assert.NotNull(toma);
        Assert.Equal("Tomas", toma.GetTableName());

        var clave = toma.FindPrimaryKey();
        Assert.NotNull(clave);
        Assert.Equal(nameof(Toma.Id), Assert.Single(clave.Properties).Name);

        var relacionMedicamento = toma.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Medicamento));

        Assert.Equal(nameof(Toma.MedicamentoId), Assert.Single(relacionMedicamento.Properties).Name);
        Assert.True(relacionMedicamento.IsRequired);
        Assert.Equal(DeleteBehavior.Restrict, relacionMedicamento.DeleteBehavior);

        Assert.Equal(
            "timestamp without time zone",
            toma.FindProperty(nameof(Toma.FechaHoraProgramada))?.GetColumnType());
        Assert.Equal(
            "timestamp without time zone",
            toma.FindProperty(nameof(Toma.FechaHoraRespuesta))?.GetColumnType());
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
