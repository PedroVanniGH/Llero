using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class MedicamentoTests
{
    private static Medicamento Crear(
        string nombre = "Ibuprofeno",
        string color = "#FF8800",
        int? intervaloHoras = null,
        int? tomasPorJornada = null,
        int stock = 10,
        DateOnly? fechaInicio = null,
        DateOnly? fechaFin = null,
        Guid? perfilId = null)
    {
        return new Medicamento(
            perfilId ?? Guid.NewGuid(),
            TipoMedicamento.Pastilla,
            nombre,
            "400 mg",
            color,
            FormaMedicamento.Redonda,
            intervaloHoras,
            tomasPorJornada,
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
    public void Constructor_SinPerfil_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(perfilId: Guid.Empty));
    }

    [Fact]
    public void Constructor_GuardaElPerfilDueno()
    {
        var perfilId = Guid.NewGuid();

        var medicamento = Crear(perfilId: perfilId);

        Assert.Equal(perfilId, medicamento.PerfilId);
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
        Assert.True(Crear(intervaloHoras: 8, tomasPorJornada: 3).EsCadaXHoras);
    }

    [Fact]
    public void Constructor_HoraFija_NoLlevaTomasPorJornada()
    {
        var medicamento = Crear(intervaloHoras: null, tomasPorJornada: null);

        Assert.Null(medicamento.TomasPorJornada);
    }

    [Fact]
    public void Constructor_HoraFijaConTomasPorJornada_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(intervaloHoras: null, tomasPorJornada: 3));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_CadaXHorasSinTomasValidas_LanzaExcepcion(int? tomasPorJornada)
    {
        Assert.Throws<DatoInvalidoException>(() => Crear(intervaloHoras: 8, tomasPorJornada: tomasPorJornada));
    }

    // Casos límite: el total de horas llega justo a 24 o queda por debajo.
    [Theory]
    [InlineData(6, 4)]
    [InlineData(8, 3)]
    [InlineData(12, 2)]
    [InlineData(24, 1)]
    [InlineData(6, 3)]
    public void Constructor_TomasPorIntervaloHasta24Horas_CreaMedicamento(int intervaloHoras, int tomasPorJornada)
    {
        var medicamento = Crear(intervaloHoras: intervaloHoras, tomasPorJornada: tomasPorJornada);

        Assert.Equal(tomasPorJornada, medicamento.TomasPorJornada);
    }

    [Theory]
    [InlineData(8, 4)]
    [InlineData(6, 5)]
    [InlineData(13, 2)]
    public void Constructor_TomasPorIntervaloSuperan24Horas_LanzaExcepcion(int intervaloHoras, int tomasPorJornada)
    {
        var excepcion = Assert.Throws<DatoInvalidoException>(
            () => Crear(intervaloHoras: intervaloHoras, tomasPorJornada: tomasPorJornada));

        Assert.Contains($"{tomasPorJornada} tomas cada {intervaloHoras} horas", excepcion.Message);
    }

    // Con un intervalo inválido, el mensaje tiene que hablar del intervalo y no de la combinación.
    [Fact]
    public void Constructor_IntervaloInvalidoConTomas_AvisaPorElIntervalo()
    {
        var excepcion = Assert.Throws<DatoInvalidoException>(() => Crear(intervaloHoras: 30, tomasPorJornada: 1));

        Assert.Contains("entre 1 y 24 horas", excepcion.Message);
    }

    // El medicamento de prueba se toma solo los lunes. El 5/10/2026 es lunes.
    private static readonly DateOnly PrimerLunes = new(2026, 10, 5);

    [Fact]
    public void EstaVigenteEl_FechaDentroDelTratamiento_EsVerdadero()
    {
        Assert.True(Crear().EstaVigenteEl(PrimerLunes));
    }

    [Fact]
    public void EstaVigenteEl_DiaQueNoEstaEnLaLista_IgualEsVerdadero()
    {
        // El día lo decide la cajita, no el medicamento: un martes también está vigente.
        Assert.True(Crear().EstaVigenteEl(PrimerLunes.AddDays(1)));
    }

    [Fact]
    public void EstaVigenteEl_AntesDeLaFechaDeInicio_EsFalso()
    {
        var medicamento = Crear(fechaInicio: PrimerLunes);

        Assert.False(medicamento.EstaVigenteEl(PrimerLunes.AddDays(-7)));
    }

    [Fact]
    public void EstaVigenteEl_ElMismoDiaDeInicio_EsVerdadero()
    {
        var medicamento = Crear(fechaInicio: PrimerLunes);

        Assert.True(medicamento.EstaVigenteEl(PrimerLunes));
    }

    [Fact]
    public void EstaVigenteEl_ElMismoDiaDeFin_EsVerdadero()
    {
        var medicamento = Crear(fechaFin: PrimerLunes.AddDays(7));

        Assert.True(medicamento.EstaVigenteEl(PrimerLunes.AddDays(7)));
    }

    [Fact]
    public void EstaVigenteEl_DespuesDeLaFechaDeFin_EsFalso()
    {
        var medicamento = Crear(fechaFin: PrimerLunes.AddDays(7));

        Assert.False(medicamento.EstaVigenteEl(PrimerLunes.AddDays(14)));
    }

    [Fact]
    public void EstaVigenteEl_SinFechaDeFin_SigueValiendoMuchoDespues()
    {
        // 100 semanas después, sigue siendo lunes.
        Assert.True(Crear().EstaVigenteEl(PrimerLunes.AddDays(7 * 100)));
    }

    [Fact]
    public void SeTomaLos_DiaConfigurado_EsVerdadero()
    {
        Assert.True(Crear().SeTomaLos(DayOfWeek.Monday));
    }

    [Fact]
    public void SeTomaLos_DiaNoConfigurado_EsFalso()
    {
        Assert.False(Crear().SeTomaLos(DayOfWeek.Tuesday));
    }
}
