using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class ConfiguracionAlarmaTests
{
    [Fact]
    public void NuevaConfiguracion_TieneLosValoresDeLaEspecificacion()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");

        Assert.Equal("usuario-1", configuracion.UsuarioId);
        Assert.Equal(1, configuracion.MinutosQueSuena);
        Assert.Equal(5, configuracion.MinutosParaVolverASonar);
        Assert.Equal(5, configuracion.MinutosDeEsperaAlPosponer);
    }

    [Fact]
    public void NuevaConfiguracion_SinUsuario_LanzaDatoInvalido()
    {
        Assert.Throws<DatoInvalidoException>(() => new ConfiguracionAlarma(" "));
    }

    [Fact]
    public void Cambiar_ValoresValidos_LosGuarda()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");

        configuracion.Cambiar(minutosQueSuena: 2, minutosParaVolverASonar: 10, minutosDeEsperaAlPosponer: 15);

        Assert.Equal(2, configuracion.MinutosQueSuena);
        Assert.Equal(10, configuracion.MinutosParaVolverASonar);
        Assert.Equal(15, configuracion.MinutosDeEsperaAlPosponer);
    }

    [Theory]
    [InlineData(0, 5, 5)]
    [InlineData(6, 5, 5)]
    [InlineData(1, 0, 5)]
    [InlineData(1, 31, 5)]
    [InlineData(1, 5, 0)]
    [InlineData(1, 5, 31)]
    public void Cambiar_FueraDeRango_LanzaDatoInvalidoYNoCambiaNada(int suena, int volver, int posponer)
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");

        Assert.Throws<DatoInvalidoException>(() => configuracion.Cambiar(suena, volver, posponer));
        Assert.Equal(1, configuracion.MinutosQueSuena);
        Assert.Equal(5, configuracion.MinutosParaVolverASonar);
        Assert.Equal(5, configuracion.MinutosDeEsperaAlPosponer);
    }
}
