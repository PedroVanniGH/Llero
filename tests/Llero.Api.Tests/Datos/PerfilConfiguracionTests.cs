using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class PerfilConfiguracionTests
{
    [Fact]
    public void Modelo_ConfiguraTablaClaveYTitular()
    {
        using var contexto = CrearContexto();

        var perfil = contexto.Model.FindEntityType(typeof(Perfil));

        Assert.NotNull(perfil);
        Assert.Equal("Perfiles", perfil.GetTableName());
        Assert.Equal(nameof(Perfil.Id), Assert.Single(perfil.FindPrimaryKey()!.Properties).Name);

        var titular = perfil.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(UsuarioAplicacion));

        Assert.Equal(nameof(Perfil.TitularUsuarioId), Assert.Single(titular.Properties).Name);
        Assert.Equal(DeleteBehavior.Cascade, titular.DeleteBehavior);
    }

    [Fact]
    public void Modelo_UnSoloPerfilPropioPorCuenta()
    {
        using var contexto = CrearContexto();

        var perfil = contexto.Model.FindEntityType(typeof(Perfil))!;

        var indice = perfil.GetIndexes().Single(i => i.GetDatabaseName() == "IX_Perfiles_PerfilPropioUnico");

        Assert.True(indice.IsUnique);
        Assert.Equal(nameof(Perfil.TitularUsuarioId), Assert.Single(indice.Properties).Name);
        Assert.Equal("\"EsACargo\" = false", indice.GetFilter());
    }

    [Fact]
    public void Modelo_TieneIndiceComunPorTitularParaBuscarSusPerfiles()
    {
        using var contexto = CrearContexto();

        var perfil = contexto.Model.FindEntityType(typeof(Perfil))!;

        var indice = perfil.GetIndexes().Single(i => i.GetDatabaseName() == "IX_Perfiles_TitularUsuarioId");

        Assert.False(indice.IsUnique);
        Assert.Null(indice.GetFilter());
    }

    [Fact]
    public void Modelo_LosVinculosSeBorranConElPerfil()
    {
        using var contexto = CrearContexto();

        var vinculo = contexto.Model.FindEntityType(typeof(Vinculo))!;

        var relacion = vinculo.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Perfil));

        Assert.Equal(nameof(Vinculo.PerfilId), Assert.Single(relacion.Properties).Name);
        Assert.True(relacion.IsRequired);
        Assert.Equal(DeleteBehavior.Cascade, relacion.DeleteBehavior);
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
