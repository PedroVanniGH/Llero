using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;
using Llero.Dominio.Reglas;

namespace Llero.Dominio.Tests;

public class ReglasConfirmacionTomaTests
{
    private static readonly DateTime HoraProgramada = new(2026, 10, 1, 8, 0, 0);

    [Theory]
    [InlineData(-15)]
    [InlineData(0)]
    [InlineData(15)]
    public void EstaDentroDelRango_HastaQuinceMinutosAntesODespues_DevuelveTrue(int minutos)
    {
        Assert.True(ReglasConfirmacionToma.EstaDentroDelRango(HoraProgramada, HoraProgramada.AddMinutes(minutos)));
    }

    [Theory]
    [InlineData(-16)]
    [InlineData(16)]
    public void EstaDentroDelRango_MasDeQuinceMinutos_DevuelveFalse(int minutos)
    {
        Assert.False(ReglasConfirmacionToma.EstaDentroDelRango(HoraProgramada, HoraProgramada.AddMinutes(minutos)));
    }

    [Fact]
    public void ValidarRango_FueraDeRango_LanzaExcepcion()
    {
        Assert.Throws<TomaFueraDeRangoException>(
            () => ReglasConfirmacionToma.ValidarRango(HoraProgramada, HoraProgramada.AddMinutes(30)));
    }

    [Theory]
    [InlineData(EstadoToma.Pendiente, EstadoToma.Tomada)]
    [InlineData(EstadoToma.Pendiente, EstadoToma.NoTomada)]
    [InlineData(EstadoToma.Pendiente, EstadoToma.Pospuesta)]
    [InlineData(EstadoToma.Pospuesta, EstadoToma.Tomada)]
    [InlineData(EstadoToma.Pospuesta, EstadoToma.NoTomada)]
    [InlineData(EstadoToma.SinConfirmar, EstadoToma.Tomada)]
    [InlineData(EstadoToma.SinConfirmar, EstadoToma.NoTomada)]
    public void EsTransicionValida_TransicionesPermitidas_DevuelveTrue(EstadoToma actual, EstadoToma nuevo)
    {
        Assert.True(ReglasConfirmacionToma.EsTransicionValida(actual, nuevo, vecesPospuesta: 0));
    }

    [Theory]
    [InlineData(EstadoToma.Tomada, EstadoToma.NoTomada)]
    [InlineData(EstadoToma.NoTomada, EstadoToma.Tomada)]
    [InlineData(EstadoToma.Pendiente, EstadoToma.Pendiente)]
    [InlineData(EstadoToma.Pendiente, EstadoToma.SinConfirmar)]
    [InlineData(EstadoToma.SinConfirmar, EstadoToma.Pospuesta)]
    public void EsTransicionValida_TransicionesNoPermitidas_DevuelveFalse(EstadoToma actual, EstadoToma nuevo)
    {
        Assert.False(ReglasConfirmacionToma.EsTransicionValida(actual, nuevo, vecesPospuesta: 0));
    }

    [Fact]
    public void EsTransicionValida_PosponerDespuesDelMaximo_DevuelveFalse()
    {
        Assert.True(ReglasConfirmacionToma.EsTransicionValida(EstadoToma.Pospuesta, EstadoToma.Pospuesta, vecesPospuesta: 1));
        Assert.False(ReglasConfirmacionToma.EsTransicionValida(EstadoToma.Pospuesta, EstadoToma.Pospuesta, vecesPospuesta: 2));
    }

    [Theory]
    [InlineData(EstadoToma.Pendiente, true)]
    [InlineData(EstadoToma.Pospuesta, true)]
    [InlineData(EstadoToma.Tomada, false)]
    [InlineData(EstadoToma.NoTomada, false)]
    [InlineData(EstadoToma.SinConfirmar, false)]
    public void PuedeMarcarseSinConfirmar_SoloSiEsperaRespuesta(EstadoToma actual, bool esperado)
    {
        Assert.Equal(esperado, ReglasConfirmacionToma.PuedeMarcarseSinConfirmar(actual));
    }

    [Theory]
    [InlineData(EstadoToma.Tomada, EstadoToma.NoTomada)]
    [InlineData(EstadoToma.NoTomada, EstadoToma.Tomada)]
    [InlineData(EstadoToma.SinConfirmar, EstadoToma.Tomada)]
    [InlineData(EstadoToma.SinConfirmar, EstadoToma.NoTomada)]
    public void EsCorreccionValida_CorreccionesPermitidas_DevuelveTrue(EstadoToma actual, EstadoToma nuevo)
    {
        Assert.True(ReglasConfirmacionToma.EsCorreccionValida(actual, nuevo));
    }

    [Theory]
    [InlineData(EstadoToma.Pendiente, EstadoToma.Tomada)]
    [InlineData(EstadoToma.Pospuesta, EstadoToma.NoTomada)]
    [InlineData(EstadoToma.Tomada, EstadoToma.Tomada)]
    [InlineData(EstadoToma.Tomada, EstadoToma.SinConfirmar)]
    [InlineData(EstadoToma.NoTomada, EstadoToma.Pospuesta)]
    public void EsCorreccionValida_CorreccionesNoPermitidas_DevuelveFalse(EstadoToma actual, EstadoToma nuevo)
    {
        Assert.False(ReglasConfirmacionToma.EsCorreccionValida(actual, nuevo));
    }

    [Theory]
    [InlineData(5, 5, true)]
    [InlineData(4, 5, true)]
    [InlineData(6, 5, false)]
    public void StockLlegoAlUmbral_ComparaStockConUmbral(int stock, int umbral, bool esperado)
    {
        Assert.Equal(esperado, ReglasConfirmacionToma.StockLlegoAlUmbral(stock, umbral));
    }
}
