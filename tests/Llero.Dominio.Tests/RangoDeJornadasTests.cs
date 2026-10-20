using Llero.Dominio.Excepciones;
using Llero.Dominio.Reglas;

namespace Llero.Dominio.Tests;

public class RangoDeJornadasTests
{
    private static readonly DateOnly Lunes = new(2026, 10, 5);

    [Fact]
    public void NuevoRango_Valido_GuardaLasFechas()
    {
        var rango = new RangoDeJornadas(Lunes, Lunes.AddDays(6));

        Assert.Equal(Lunes, rango.Desde);
        Assert.Equal(Lunes.AddDays(6), rango.Hasta);
        Assert.Equal(7, rango.CantidadDeDias);
    }

    [Fact]
    public void NuevoRango_UnSoloDia_EsValido()
    {
        var rango = new RangoDeJornadas(Lunes, Lunes);

        Assert.Equal(1, rango.CantidadDeDias);
    }

    [Fact]
    public void NuevoRango_HastaAntesQueDesde_LanzaDatoInvalido()
    {
        Assert.Throws<DatoInvalidoException>(() => new RangoDeJornadas(Lunes, Lunes.AddDays(-1)));
    }

    [Fact]
    public void NuevoRango_ElMaximoDeDias_EsValido()
    {
        var rango = new RangoDeJornadas(Lunes, Lunes.AddDays(RangoDeJornadas.MaximoDias - 1));

        Assert.Equal(RangoDeJornadas.MaximoDias, rango.CantidadDeDias);
    }

    [Fact]
    public void NuevoRango_MasDelMaximo_LanzaDatoInvalido()
    {
        Assert.Throws<DatoInvalidoException>(() => new RangoDeJornadas(Lunes, Lunes.AddDays(RangoDeJornadas.MaximoDias)));
    }

    [Fact]
    public void Contiene_FechasDelBorde_SonParteDelRango()
    {
        var rango = new RangoDeJornadas(Lunes, Lunes.AddDays(2));

        Assert.True(rango.Contiene(Lunes));
        Assert.True(rango.Contiene(Lunes.AddDays(2)));
        Assert.False(rango.Contiene(Lunes.AddDays(-1)));
        Assert.False(rango.Contiene(Lunes.AddDays(3)));
    }
}
