using Llero.Dominio.Entidades;

namespace Llero.App.Servicios.Dtos;

/// <summary>Cómo suenan las alarmas de la cuenta, en minutos (mismo formato que en Llero.Api).</summary>
public record ConfiguracionAlarmaDto(int MinutosQueSuena, int MinutosParaVolverASonar, int MinutosDeEsperaAlPosponer)
{
    /// <summary>Los valores de fábrica de la especificación (1, 5 y 5 minutos).</summary>
    public static ConfiguracionAlarmaDto DeFabrica { get; } = new(1, 5, 5);

    /// <summary>
    /// Arma la entidad del dominio para hacer las cuentas de las alarmas con las mismas reglas que la API.
    /// En la App solo se usa para calcular: el usuario no importa, por eso se usa el email de la sesión.
    /// </summary>
    /// <exception cref="Llero.Dominio.Excepciones.DatoInvalidoException">Si algún valor está fuera de rango.</exception>
    public ConfiguracionAlarma ADominio(string usuario)
    {
        var configuracion = new ConfiguracionAlarma(usuario);
        configuracion.Cambiar(MinutosQueSuena, MinutosParaVolverASonar, MinutosDeEsperaAlPosponer);
        return configuracion;
    }
}
