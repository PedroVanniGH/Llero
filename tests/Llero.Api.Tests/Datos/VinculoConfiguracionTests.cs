using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class VinculoConfiguracionTests
{
    [Fact]
    public void Modelo_ConfiguraTablaYCuentaVinculada()
    {
        using var contexto = CrearContexto();

        var vinculo = contexto.Model.FindEntityType(typeof(Vinculo));

        Assert.NotNull(vinculo);
        Assert.Equal("Vinculos", vinculo.GetTableName());

        var cuenta = vinculo.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(UsuarioAplicacion));

        Assert.Equal(nameof(Vinculo.UsuarioId), Assert.Single(cuenta.Properties).Name);
        Assert.Equal(DeleteBehavior.Cascade, cuenta.DeleteBehavior);
    }

    [Fact]
    public void Modelo_UnSoloVinculoPorPersonaYPerfil()
    {
        using var contexto = CrearContexto();

        var vinculo = contexto.Model.FindEntityType(typeof(Vinculo))!;

        var indice = vinculo.GetIndexes()
            .Single(i => i.Properties.Select(p => p.Name)
                .SequenceEqual(new[] { nameof(Vinculo.PerfilId), nameof(Vinculo.UsuarioId) }));

        Assert.True(indice.IsUnique);
    }

    [Fact]
    public void Modelo_GuardaElTipoComoTexto()
    {
        using var contexto = CrearContexto();

        var tipo = contexto.Model.FindEntityType(typeof(Vinculo))!.FindProperty(nameof(Vinculo.Tipo))!;

        Assert.Equal(typeof(string), tipo.GetProviderClrType());
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
