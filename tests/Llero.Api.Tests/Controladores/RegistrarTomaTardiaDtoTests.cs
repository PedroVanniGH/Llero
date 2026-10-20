using Llero.Api.Controladores.Dtos;

namespace Llero.Api.Tests.Controladores;

public class RegistrarTomaTardiaDtoTests
{
    [Fact]
    public void HoraRealUtc_ConHoraArgentina_LaPasaAUtc()
    {
        // 12:40 en Argentina (UTC−3) son las 15:40 UTC.
        var dto = new RegistrarTomaTardiaDto(new DateTimeOffset(2026, 10, 5, 12, 40, 0, TimeSpan.FromHours(-3)));

        var hora = dto.HoraRealUtc;

        Assert.Equal(new DateTime(2026, 10, 5, 15, 40, 0), hora);
        Assert.Equal(DateTimeKind.Utc, hora.Kind);
    }

    [Fact]
    public void HoraRealUtc_EnUtc_QuedaIgual()
    {
        var dto = new RegistrarTomaTardiaDto(new DateTimeOffset(2026, 10, 5, 15, 40, 0, TimeSpan.Zero));

        Assert.Equal(new DateTime(2026, 10, 5, 15, 40, 0, DateTimeKind.Utc), dto.HoraRealUtc);
    }
}
