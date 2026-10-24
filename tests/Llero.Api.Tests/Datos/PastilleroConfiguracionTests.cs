using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class PastilleroConfiguracionTests
{
    [Fact]
    public void Modelo_ConfiguraTablaClaveYRelacionConMomentos()
    {
        using var contexto = CrearContexto();

        var pastillero = contexto.Model.FindEntityType(typeof(Pastillero));
        var momento = contexto.Model.FindEntityType(typeof(Momento));

        Assert.NotNull(pastillero);
        Assert.NotNull(momento);
        Assert.Equal("Pastilleros", pastillero.GetTableName());

        var clave = pastillero.FindPrimaryKey();
        Assert.NotNull(clave);
        Assert.Equal(nameof(Pastillero.Id), Assert.Single(clave.Properties).Name);

        var relacion = momento.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Pastillero));

        Assert.Equal(nameof(Momento.PastilleroId), Assert.Single(relacion.Properties).Name);
        Assert.True(relacion.IsRequired);
        Assert.Equal(DeleteBehavior.Cascade, relacion.DeleteBehavior);

        var indiceMomento = momento.GetIndexes()
            .Single(indice => indice.Properties.Select(propiedad => propiedad.Name)
                .SequenceEqual(new[] { nameof(Momento.PastilleroId), nameof(Momento.Parte) }));

        Assert.True(indiceMomento.IsUnique);
    }

    [Fact]
    public void Modelo_UnPastilleroPorPerfil()
    {
        using var contexto = CrearContexto();

        var pastillero = contexto.Model.FindEntityType(typeof(Pastillero))!;

        var relacion = pastillero.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Perfil));

        Assert.Equal(nameof(Pastillero.PerfilId), Assert.Single(relacion.Properties).Name);
        Assert.Equal(DeleteBehavior.Cascade, relacion.DeleteBehavior);

        var indice = pastillero.GetIndexes()
            .Single(i => i.Properties.Single().Name == nameof(Pastillero.PerfilId));

        Assert.True(indice.IsUnique);
    }

    [Fact]
    public void Modelo_GuardaLaConfiguracionDeLaDistribucionPersonalizada()
    {
        using var contexto = CrearContexto();
        var pastillero = contexto.Model.FindEntityType(typeof(Pastillero))!;

        Assert.Equal(typeof(string), pastillero.FindProperty(nameof(Pastillero.TipoDistribucion))!.GetProviderClrType());
        Assert.Equal(typeof(string), pastillero.FindProperty(nameof(Pastillero.Forma))!.GetProviderClrType());
        Assert.True(pastillero.FindProperty(nameof(Pastillero.FilasPersonalizadas))!.IsNullable);
        Assert.True(pastillero.FindProperty(nameof(Pastillero.ColumnasPersonalizadas))!.IsNullable);
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
