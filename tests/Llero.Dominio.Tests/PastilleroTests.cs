using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class PastilleroTests
{
    private static readonly Momento Manana = new(MomentoDia.Manana, new TimeOnly(8, 0));
    private static readonly Momento Noche = new(MomentoDia.Noche, new TimeOnly(21, 0));

    [Fact]
    public void Constructor_Semanal_ArmaUnCasilleroPorDiaYMomento()
    {
        var pastillero = new Pastillero("Mi pastillero", ModalidadPastillero.Semanal, new[] { Manana, Noche });

        Assert.Equal(14, pastillero.Casilleros.Count);
    }

    [Fact]
    public void Constructor_Diario_ArmaUnCasilleroPorMomento()
    {
        var pastillero = new Pastillero("Mi pastillero", ModalidadPastillero.Diario, new[] { Manana, Noche });

        Assert.Equal(2, pastillero.Casilleros.Count);
        Assert.All(pastillero.Casilleros, c => Assert.Null(c.Dia));
    }

    [Fact]
    public void Constructor_SinMomentos_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(
            () => new Pastillero("Mi pastillero", ModalidadPastillero.Semanal, Array.Empty<Momento>()));
    }

    [Fact]
    public void Constructor_MomentoRepetido_LanzaExcepcion()
    {
        var otraManana = new Momento(MomentoDia.Manana, new TimeOnly(9, 0));

        Assert.Throws<DatoInvalidoException>(
            () => new Pastillero("Mi pastillero", ModalidadPastillero.Semanal, new[] { Manana, otraManana }));
    }
}
