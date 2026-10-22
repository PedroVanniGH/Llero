using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class IndicacionDeRecetaTests
{
    private static readonly DateOnly Inicio = new(2026, 10, 5);

    private static IndicacionDeReceta Crear(
        string nombre = "Ibuprofeno",
        ParteDelDia[]? partes = null,
        int? intervaloHoras = null,
        int? tomasPorJornada = null,
        DayOfWeek[]? dias = null)
    {
        return new IndicacionDeReceta(
            TipoMedicamento.Pastilla,
            nombre,
            "400 mg",
            partes ?? [ParteDelDia.Manana],
            intervaloHoras,
            tomasPorJornada,
            dias ?? [DayOfWeek.Monday],
            Inicio,
            Inicio.AddDays(30),
            "Con comida");
    }

    [Fact]
    public void Constructor_DatosValidos_GuardaLaIndicacion()
    {
        var indicacion = Crear(nombre: "  Ibuprofeno  ", partes: [ParteDelDia.Manana, ParteDelDia.Noche]);

        Assert.NotEqual(Guid.Empty, indicacion.Id);
        Assert.Equal("Ibuprofeno", indicacion.NombreMedicamento);
        Assert.Equal(2, indicacion.Partes.Count);
        Assert.False(indicacion.EsCadaXHoras);
    }

    [Fact]
    public void Constructor_SinPartesDelDia_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(partes: []));
    }

    [Fact]
    public void Constructor_CadaXHorasConDosPartes_LanzaExcepcion()
    {
        // Cada X horas arranca en un solo momento: con dos se armarían dos series el mismo día.
        Assert.Throws<DatoInvalidoException>(
            () => Crear(partes: [ParteDelDia.Manana, ParteDelDia.Noche], intervaloHoras: 8, tomasPorJornada: 3));
    }

    [Fact]
    public void Constructor_CadaXHorasConUnaParte_EsValida()
    {
        var indicacion = Crear(partes: [ParteDelDia.Manana], intervaloHoras: 8, tomasPorJornada: 3);

        Assert.True(indicacion.EsCadaXHoras);
    }

    // Estas dos reglas no están escritas en IndicacionDeReceta: vienen de Medicamento (se reutilizan).
    [Fact]
    public void Constructor_SinNombre_UsaLaReglaDeMedicamento()
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(nombre: "   "));
    }

    [Fact]
    public void Constructor_IntervaloInvalido_UsaLaReglaDeMedicamento()
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(intervaloHoras: 30, tomasPorJornada: 1));
    }

    [Fact]
    public void TerminoAntesDe_DespuesDeLaFechaDeFin_EsTrue()
    {
        var indicacion = Crear();

        Assert.False(indicacion.TerminoAntesDe(Inicio.AddDays(30)));
        Assert.True(indicacion.TerminoAntesDe(Inicio.AddDays(31)));
    }
}
