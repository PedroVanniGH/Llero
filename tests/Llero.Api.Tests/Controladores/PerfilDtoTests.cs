using Llero.Api.Controladores.Dtos;
using Llero.Dominio.Entidades;

namespace Llero.Api.Tests.Controladores;

public class PerfilDtoTests
{
    private const string Titular = "usuario-titular";
    private const string Cuidador = "usuario-cuidador";
    private static readonly DateTime Ahora = new(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Desde_ParaElTitular_TieneAccesoTotalYSinVinculo()
    {
        var perfil = Perfil.CrearACargo(Titular, "Tomi");

        var dto = PerfilDto.Desde(perfil, Titular);

        Assert.Equal("Tomi", dto.Nombre);
        Assert.True(dto.EsACargo);
        Assert.Equal(NivelDeAcceso.Total, dto.Acceso);
        Assert.Null(dto.Vinculo);
    }

    [Fact]
    public void Desde_ParaUnCuidador_TieneLecturaYDiceComoEstaVinculado()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");
        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora);
        perfil.AceptarInvitacion(codigo, Cuidador, [TipoVinculo.Cuidador], Ahora);

        var dto = PerfilDto.Desde(perfil, Cuidador);

        Assert.Equal(NivelDeAcceso.Lectura, dto.Acceso);
        Assert.Equal(TipoVinculo.Cuidador, dto.Vinculo);
    }
}
