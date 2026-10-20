using Llero.Api.Controladores.Dtos;
using Llero.Dominio.Entidades;

namespace Llero.Api.Tests.Controladores;

public class ConfiguracionAlarmaDtoTests
{
    [Fact]
    public void Desde_CopiaLosTresTiempos()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");
        configuracion.Cambiar(minutosQueSuena: 2, minutosParaVolverASonar: 10, minutosDeEsperaAlPosponer: 15);

        var dto = ConfiguracionAlarmaDto.Desde(configuracion);

        Assert.Equal(new ConfiguracionAlarmaDto(2, 10, 15), dto);
    }

    [Fact]
    public void Desde_ConfiguracionNueva_TieneLosValoresDeFabrica()
    {
        var dto = ConfiguracionAlarmaDto.Desde(new ConfiguracionAlarma("usuario-1"));

        Assert.Equal(new ConfiguracionAlarmaDto(1, 5, 5), dto);
    }
}
