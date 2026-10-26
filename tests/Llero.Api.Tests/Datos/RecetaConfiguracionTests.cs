using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class RecetaConfiguracionTests
{
    [Fact]
    public void Modelo_ConfiguraTablaYPerfilDeLaReceta()
    {
        using var contexto = CrearContexto();

        var receta = contexto.Model.FindEntityType(typeof(Receta))!;

        Assert.Equal("Recetas", receta.GetTableName());

        var perfil = receta.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(Perfil));
        Assert.Equal(nameof(Receta.PerfilId), Assert.Single(perfil.Properties).Name);
        Assert.Equal(DeleteBehavior.Cascade, perfil.DeleteBehavior);

        var profesional = receta.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(UsuarioAplicacion));
        Assert.Equal(nameof(Receta.ProfesionalUsuarioId), Assert.Single(profesional.Properties).Name);
        Assert.Equal(DeleteBehavior.NoAction, profesional.DeleteBehavior);
    }

    [Fact]
    public void Modelo_LasIndicacionesSonParteDeLaRecetaEnSuPropiaTabla()
    {
        using var contexto = CrearContexto();

        var indicacion = contexto.Model.FindEntityType(typeof(IndicacionDeReceta))!;

        Assert.True(indicacion.IsOwned());
        Assert.Equal("IndicacionesDeReceta", indicacion.GetTableName());
        Assert.Equal("text[]", indicacion.FindProperty(nameof(IndicacionDeReceta.Partes))!.GetColumnType());
        Assert.Equal("text[]", indicacion.FindProperty(nameof(IndicacionDeReceta.Dias))!.GetColumnType());
    }

    [Fact]
    public void Modelo_NoGuardaElEstadoCalculado()
    {
        using var contexto = CrearContexto();

        var receta = contexto.Model.FindEntityType(typeof(Receta))!;

        Assert.Null(receta.FindProperty(nameof(Receta.EstaAplicada)));
        Assert.Null(receta.FindProperty(nameof(Receta.EstaAnulada)));
    }

    [Fact]
    public void Modelo_GuardaSiLaDejoElPacienteConFalsePorDefecto()
    {
        using var contexto = CrearContexto();

        var propiedad = contexto.Model.FindEntityType(typeof(Receta))!.FindProperty(nameof(Receta.LaDejoElPaciente));

        // Las recetas anteriores quedan en false: hasta ese cambio solo podía anular el profesional.
        Assert.NotNull(propiedad);
        Assert.False(propiedad.IsNullable);
    }

    [Fact]
    public void Modelo_ElMedicamentoPuedeVenirDeUnaRecetaSinBorradoEnCascada()
    {
        using var contexto = CrearContexto();

        var medicamento = contexto.Model.FindEntityType(typeof(Medicamento))!;
        var relacion = medicamento.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(Receta));

        Assert.Equal(nameof(Medicamento.RecetaId), Assert.Single(relacion.Properties).Name);
        Assert.False(relacion.IsRequired);
        Assert.Equal(DeleteBehavior.NoAction, relacion.DeleteBehavior);
        Assert.Null(medicamento.FindProperty(nameof(Medicamento.FueIndicadoPorProfesional)));
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
