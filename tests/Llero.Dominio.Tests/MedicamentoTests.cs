using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class MedicamentoTests
{
    private static Medicamento Crear(
        string nombre = "Ibuprofeno",
        string color = "#FF8800",
        int? intervaloHoras = null,
        int stock = 10)
    {
        return new Medicamento(
            TipoMedicamento.Pastilla,
            nombre,
            "400 mg",
            color,
            FormaMedicamento.Redonda,
            intervaloHoras,
            new[] { DayOfWeek.Monday },
            new DateOnly(2026, 10, 1),
            fechaFin: null,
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
}
