using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class CodigoInvitacionConfiguracionTests
{
    [Fact]
    public void Modelo_ConfiguraTablaYPerfilQueInvita()
    {
        using var contexto = CrearContexto();

        var codigo = contexto.Model.FindEntityType(typeof(CodigoInvitacion));

        Assert.NotNull(codigo);
        Assert.Equal("CodigosInvitacion", codigo.GetTableName());

        var perfil = codigo.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(Perfil));

        Assert.Equal(nameof(CodigoInvitacion.PerfilId), Assert.Single(perfil.Properties).Name);
        Assert.Equal(DeleteBehavior.Cascade, perfil.DeleteBehavior);
    }

    [Fact]
    public void Modelo_TextoUnicoYDeLargoFijo()
    {
        using var contexto = CrearContexto();

        var codigo = contexto.Model.FindEntityType(typeof(CodigoInvitacion))!;
        var texto = codigo.FindProperty(nameof(CodigoInvitacion.Texto))!;

        Assert.Equal(CodigoInvitacion.Largo, texto.GetMaxLength());
        Assert.True(texto.IsFixedLength());

        var indice = codigo.GetIndexes()
            .Single(i => i.Properties.Single().Name == nameof(CodigoInvitacion.Texto));

        Assert.True(indice.IsUnique);
    }

    [Fact]
    public void Modelo_NoGuardaLosDatosCalculados()
    {
        using var contexto = CrearContexto();

        var codigo = contexto.Model.FindEntityType(typeof(CodigoInvitacion))!;

        Assert.Null(codigo.FindProperty(nameof(CodigoInvitacion.FechaHoraVencimiento)));
        Assert.Null(codigo.FindProperty(nameof(CodigoInvitacion.FueUsado)));
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
