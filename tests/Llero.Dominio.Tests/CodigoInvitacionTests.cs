using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class CodigoInvitacionTests
{
    private static readonly DateTime Creacion = new(2026, 10, 1, 8, 0, 0);
    private static readonly Guid PerfilId = Guid.NewGuid();

    [Fact]
    public void Generar_CreaCodigoDelLargoYConCaracteresPermitidos()
    {
        var codigo = CodigoInvitacion.Generar(PerfilId, TipoVinculo.Cuidador, Creacion);

        Assert.Equal(CodigoInvitacion.Largo, codigo.Texto.Length);
        Assert.All(codigo.Texto, c => Assert.Contains(c, CodigoInvitacion.CaracteresPermitidos));
        Assert.Equal(TipoVinculo.Cuidador, codigo.Tipo);
        Assert.Equal(PerfilId, codigo.PerfilId);
        Assert.False(codigo.FueUsado);
    }

    [Fact]
    public void Generar_DosVeces_DaCodigosDistintos()
    {
        var primero = CodigoInvitacion.Generar(PerfilId, TipoVinculo.Cuidador, Creacion);
        var segundo = CodigoInvitacion.Generar(PerfilId, TipoVinculo.Cuidador, Creacion);

        Assert.NotEqual(primero.Texto, segundo.Texto);
    }

    [Fact]
    public void Vencimiento_EsVeinticuatroHorasDespuesDeLaCreacion()
    {
        var codigo = CodigoInvitacion.Generar(PerfilId, TipoVinculo.Profesional, Creacion);

        Assert.Equal(Creacion.AddHours(24), codigo.FechaHoraVencimiento);
    }

    [Theory]
    [InlineData("abcd-2345")]
    [InlineData("ABCD 2345")]
    [InlineData(" abcd2345 ")]
    public void Constructor_NormalizaElTexto(string texto)
    {
        var codigo = new CodigoInvitacion(PerfilId, texto, TipoVinculo.Cuidador, Creacion);

        Assert.Equal("ABCD2345", codigo.Texto);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABC")]
    [InlineData("ABCD23456")]
    [InlineData("ABCD0123")] // 0 y 1 no están permitidos
    public void Constructor_TextoInvalido_LanzaExcepcion(string texto)
    {
        Assert.Throws<DatoInvalidoException>(
            () => new CodigoInvitacion(PerfilId, texto, TipoVinculo.Cuidador, Creacion));
    }

    [Fact]
    public void Usar_DentroDeLaVigencia_LoMarcaComoUsado()
    {
        var codigo = CodigoInvitacion.Generar(PerfilId, TipoVinculo.Cuidador, Creacion);
        var ahora = Creacion.AddHours(23);

        codigo.Usar(ahora);

        Assert.True(codigo.FueUsado);
        Assert.Equal(ahora, codigo.FechaHoraUso);
        Assert.False(codigo.EstaVigente(ahora));
    }

    [Fact]
    public void Usar_DosVeces_LanzaExcepcion()
    {
        var codigo = CodigoInvitacion.Generar(PerfilId, TipoVinculo.Cuidador, Creacion);
        codigo.Usar(Creacion.AddHours(1));

        Assert.Throws<CodigoYaUsadoException>(() => codigo.Usar(Creacion.AddHours(2)));
    }

    [Theory]
    [InlineData(24)]
    [InlineData(48)]
    public void Usar_Vencido_LanzaExcepcionYNoLoMarcaComoUsado(int horas)
    {
        var codigo = CodigoInvitacion.Generar(PerfilId, TipoVinculo.Cuidador, Creacion);

        Assert.Throws<CodigoVencidoException>(() => codigo.Usar(Creacion.AddHours(horas)));
        Assert.False(codigo.FueUsado);
    }

    [Fact]
    public void EstaVigente_JustoAntesDeVencer_EsTrue()
    {
        var codigo = CodigoInvitacion.Generar(PerfilId, TipoVinculo.Cuidador, Creacion);

        Assert.True(codigo.EstaVigente(Creacion.AddHours(24).AddSeconds(-1)));
        Assert.False(codigo.EstaVigente(Creacion.AddHours(24)));
    }
}
