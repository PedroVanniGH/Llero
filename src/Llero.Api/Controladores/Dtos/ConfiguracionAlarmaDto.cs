using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Cómo suenan las alarmas de la cuenta, en minutos. Se usa para leerla y para cambiarla.
/// Los rangos válidos los controla el dominio (<see cref="ConfiguracionAlarma.Cambiar"/>).
/// </summary>
public record ConfiguracionAlarmaDto(int MinutosQueSuena, int MinutosParaVolverASonar, int MinutosDeEsperaAlPosponer)
{
    public static ConfiguracionAlarmaDto Desde(ConfiguracionAlarma configuracion)
    {
        return new ConfiguracionAlarmaDto(
            configuracion.MinutosQueSuena,
            configuracion.MinutosParaVolverASonar,
            configuracion.MinutosDeEsperaAlPosponer);
    }
}
