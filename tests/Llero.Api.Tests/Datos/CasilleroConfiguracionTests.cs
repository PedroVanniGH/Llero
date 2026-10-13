using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class CasilleroConfiguracionTests
{
    [Fact]
    public void Modelo_ConfiguraTablaClaveYRelacionesDeCasillero()
    {
        using var contexto = CrearContexto();

        var casillero = contexto.Model.FindEntityType(typeof(Casillero));

        Assert.NotNull(casillero);
        Assert.Equal("Casilleros", casillero.GetTableName());

        var clave = casillero.FindPrimaryKey();
        Assert.NotNull(clave);
        Assert.Equal(nameof(Casillero.Id), Assert.Single(clave.Properties).Name);

        var relacionPastillero = casillero.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Pastillero));

        Assert.Equal(nameof(Casillero.PastilleroId), Assert.Single(relacionPastillero.Properties).Name);
        Assert.Equal(DeleteBehavior.Cascade, relacionPastillero.DeleteBehavior);

        var relacionMomento = casillero.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Momento));

        Assert.Equal(
            new[] { nameof(Casillero.PastilleroId), nameof(Casillero.MomentoId) },
            relacionMomento.Properties.Select(propiedad => propiedad.Name));
        Assert.Equal(DeleteBehavior.NoAction, relacionMomento.DeleteBehavior);
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
