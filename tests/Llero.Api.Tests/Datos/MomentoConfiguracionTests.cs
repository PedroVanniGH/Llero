using Llero.Api.Datos;
using Llero.Dominio.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Llero.Api.Tests.Datos;

public class MomentoConfiguracionTests
{
    [Fact]
    public void Modelo_ConfiguraTablaClaveYTiposDeMomento()
    {
        using var contexto = CrearContexto();

        var entidad = contexto.Model.FindEntityType(typeof(Momento));

        Assert.NotNull(entidad);
        Assert.Equal("Momentos", entidad.GetTableName());

        var clave = entidad.FindPrimaryKey();
        Assert.NotNull(clave);
        Assert.Equal(nameof(Momento.Id), Assert.Single(clave.Properties).Name);

        var identificador = entidad.FindProperty(nameof(Momento.Identificador));
        Assert.NotNull(identificador);
        Assert.Equal(typeof(string), identificador.GetTypeMapping().Converter?.ProviderClrType);

        var hora = entidad.FindProperty(nameof(Momento.HoraConfigurada));
        Assert.NotNull(hora);
        Assert.Equal("time without time zone", hora.GetColumnType());
    }

    private static ContextoAplicacion CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<ContextoAplicacion>()
            .UseNpgsql("Host=localhost;Database=llero_tests;Username=test")
            .Options;

        return new ContextoAplicacion(opciones);
    }
}
