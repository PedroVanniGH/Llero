using Llero.Api.Seguridad;

namespace Llero.Api.Tests.Seguridad;

public class ClaveDeRevisionTests
{
    [Fact]
    public void EsValida_ClaveIgual_EsTrue()
    {
        Assert.True(ClaveDeRevision.EsValida("clave-larga-del-cron", "clave-larga-del-cron"));
    }

    [Theory]
    [InlineData("otra-clave")]
    [InlineData("clave-larga-del-cro")]
    [InlineData("")]
    [InlineData(null)]
    public void EsValida_ClaveDistintaOFaltante_EsFalse(string? recibida)
    {
        Assert.False(ClaveDeRevision.EsValida(recibida, "clave-larga-del-cron"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EsValida_SinClaveConfigurada_RechazaTodo(string? configurada)
    {
        // Si alguien se olvidó de cargar el secreto, el endpoint queda cerrado (y no abierto a cualquiera).
        Assert.False(ClaveDeRevision.EsValida(configurada, configurada));
    }
}
