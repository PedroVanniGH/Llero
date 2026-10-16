using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class MedicamentoTests
{
    private static Medicamento Crear(
        string nombre = "Ibuprofeno",
        string color = "#FF8800",
        int? intervaloHoras = null,
        int stock = 10,
        DateOnly? fechaInicio = null,
        DateOnly? fechaFin = null)
    {
        return new Medicamento(
            TipoMedicamento.Pastilla,
            nombre,
            "400 mg",
            color,
            FormaMedicamento.Redonda,
            intervaloHoras,
            new[] { DayOfWeek.Monday },
            fechaInicio ?? new DateOnly(2026, 10, 1),
            fechaFin,
            stock,
            umbralReposicion: 3,
            "Tomar con comida");
    }

    [Fact]
    public void Constructor_DatosValidos_CreaMedicamento()
    {
        var medicamento = Crear();

        Assert.NotEqual(Guid.Empty, medicamento.Id);
        Assert.Equal("Ibuprofeno", medicamento.Nombre);
        Assert.Equal(FormaMedicamento.Redonda, medicamento.Forma);
        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public void Constructor_StockNegativo_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(stock: -1));
    }

    [Fact]
    public void Constructor_NombreVacio_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(nombre: "  "));
    }

    [Fact]
    public void Constructor_ColorSinFormatoHex_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(color: "naranja"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void Constructor_IntervaloFueraDeRango_LanzaExcepcion(int intervaloHoras)
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(intervaloHoras: intervaloHoras));
    }

    [Fact]
    public void EsCadaXHoras_SinIntervalo_EsHoraFija()
    {
        Assert.False(Crear(intervaloHoras: null).EsCadaXHoras);
    }

    [Fact]
    public void EsCadaXHoras_ConIntervalo_EsCadaXHoras()
    {
        Assert.True(Crear(intervaloHoras: 8).EsCadaXHoras);
    }

    // El medicamento de prueba se toma solo los lunes. El 5/10/2026 es lunes.
    private static readonly DateOnly PrimerLunes = new(2026, 10, 5);

    [Fact]
    public void CorrespondeEl_LunesDentroDelTratamiento_EsVerdadero()
    {
        Assert.True(Crear().CorrespondeEl(PrimerLunes));
    }

    [Fact]
    public void CorrespondeEl_DiaQueNoEstaEnLaLista_EsFalso()
    {
        // Martes.
        Assert.False(Crear().CorrespondeEl(PrimerLunes.AddDays(1)));
    }

    [Fact]
    public void CorrespondeEl_AntesDeLaFechaDeInicio_EsFalso()
    {
        var medicamento = Crear(fechaInicio: PrimerLunes);

        Assert.False(medicamento.CorrespondeEl(PrimerLunes.AddDays(-7)));
    }

    [Fact]
    public void CorrespondeEl_ElMismoDiaDeInicio_EsVerdadero()
    {
        var medicamento = Crear(fechaInicio: PrimerLunes);

        Assert.True(medicamento.CorrespondeEl(PrimerLunes));
    }

    [Fact]
    public void CorrespondeEl_ElMismoDiaDeFin_EsVerdadero()
    {
        var medicamento = Crear(fechaFin: PrimerLunes.AddDays(7));

        Assert.True(medicamento.CorrespondeEl(PrimerLunes.AddDays(7)));
    }

    [Fact]
    public void CorrespondeEl_DespuesDeLaFechaDeFin_EsFalso()
    {
        var medicamento = Crear(fechaFin: PrimerLunes.AddDays(7));

        Assert.False(medicamento.CorrespondeEl(PrimerLunes.AddDays(14)));
    }

    [Fact]
    public void CorrespondeEl_SinFechaDeFin_SigueValiendoMuchoDespues()
    {
        // 100 semanas después, sigue siendo lunes.
        Assert.True(Crear().CorrespondeEl(PrimerLunes.AddDays(7 * 100)));
    }
}
