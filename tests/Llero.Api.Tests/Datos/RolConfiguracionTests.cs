using Llero.Api.Datos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Llero.Api.Tests.Datos;

public class RolConfiguracionTests
{
    [Fact]
    public void Modelo_CargaLosTresRolesComoDatosIniciales()
    {
        using var contexto = CrearContexto();

        var rol = ModeloDeDiseno(contexto).FindEntityType(typeof(IdentityRole))!;

        var nombres = rol.GetSeedData()
            .Select(fila => (string)fila[nameof(IdentityRole.Name)]!)
            .OrderBy(nombre => nombre);

        Assert.Equal(
            new[] { NombresDeRoles.Cuidador, NombresDeRoles.Paciente, NombresDeRoles.Profesional },
            nombres);
    }

    [Fact]
    public void Modelo_ElNombreNormalizadoEstaEnMayusculas()
    {
        using var contexto = CrearContexto();

        var rol = ModeloDeDiseno(contexto).FindEntityType(typeof(IdentityRole))!;

        Assert.All(rol.GetSeedData(), fila =>
            Assert.Equal(
                ((string)fila[nameof(IdentityRole.Name)]!).ToUpperInvariant(),
                fila[nameof(IdentityRole.NormalizedName)]));
    }

    // Los datos iniciales (HasData) solo están en el modelo de diseño, el que usan las migraciones.
    private static IModel ModeloDeDiseno(ContextoAplicacion contexto)
    {
        return contexto.GetService<IDesignTimeModel>().Model;
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
