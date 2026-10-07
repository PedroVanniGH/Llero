using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class TomaTests
{
    private static readonly DateTime HoraProgramada = new(2026, 10, 1, 8, 0, 0);

    private static Medicamento CrearMedicamento(int stock = 10, int umbral = 3)
    {
        return new Medicamento(
            TipoMedicamento.Pastilla,
            "Ibuprofeno",
            "400 mg",
            "#FF8800",
            FormaMedicamento.Redonda,
            TipoHorario.HoraFija,
            intervaloHoras: null,
            new[] { DayOfWeek.Monday, DayOfWeek.Wednesday },
            new DateOnly(2026, 10, 1),
            fechaFin: null,
            stock,
            umbral,
            "Tomar con comida");
    }

    [Fact]
    public void NuevaToma_EmpiezaPendiente()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada);

        Assert.Equal(EstadoToma.Pendiente, toma.Estado);
        Assert.Null(toma.FechaHoraRespuesta);
    }

    [Fact]
    public void Confirmar_TomadaDentroDelRango_CambiaEstadoYRegistraRespuesta()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada);
        var ahora = HoraProgramada.AddMinutes(10);

        toma.Confirmar(EstadoToma.Tomada, ahora);

        Assert.Equal(EstadoToma.Tomada, toma.Estado);
        Assert.Equal(ahora, toma.FechaHoraRespuesta);
    }

    [Theory]
    [InlineData(-20)]
    [InlineData(20)]
    public void Confirmar_TomadaFueraDelRango_LanzaExcepcionYNoCambiaNada(int minutos)
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada);

        Assert.Throws<TomaFueraDeRangoException>(
            () => toma.Confirmar(EstadoToma.Tomada, HoraProgramada.AddMinutes(minutos)));

        Assert.Equal(EstadoToma.Pendiente, toma.Estado);
        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public void Confirmar_NoTomadaFueraDelRango_SePermite()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada);

        toma.Confirmar(EstadoToma.NoTomada, HoraProgramada.AddHours(2));

        Assert.Equal(EstadoToma.NoTomada, toma.Estado);
    }

    [Fact]
    public void Confirmar_TransicionInvalida_LanzaExcepcion()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada);
        toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.Throws<TransicionDeEstadoInvalidaException>(
            () => toma.Confirmar(EstadoToma.NoTomada, HoraProgramada));
    }

    [Fact]
    public void Confirmar_Tomada_DescuentaUnaUnidadDeStock()
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada);

        toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.Equal(9, medicamento.Stock);
    }

    [Fact]
    public void Confirmar_NoTomada_NoDescuentaStock()
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada);

        toma.Confirmar(EstadoToma.NoTomada, HoraProgramada);

        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public void Confirmar_StockQuedaEnUmbral_DevuelveAvisoDeReposicion()
    {
        var toma = new Toma(CrearMedicamento(stock: 4, umbral: 3), HoraProgramada);

        bool aviso = toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.True(aviso);
    }

    [Fact]
    public void Confirmar_StockQuedaPorEncimaDelUmbral_NoDevuelveAviso()
    {
        var toma = new Toma(CrearMedicamento(stock: 10, umbral: 3), HoraProgramada);

        bool aviso = toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.False(aviso);
    }

    [Fact]
    public void Confirmar_TomadaSinStock_LanzaExcepcionYNoCambiaEstado()
    {
        var toma = new Toma(CrearMedicamento(stock: 0, umbral: 0), HoraProgramada);

        Assert.Throws<StockInsuficienteException>(
            () => toma.Confirmar(EstadoToma.Tomada, HoraProgramada));

        Assert.Equal(EstadoToma.Pendiente, toma.Estado);
    }

    [Fact]
    public void Confirmar_PosponerDosVeces_PermiteYLaTerceraLanzaExcepcion()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada);

        toma.Confirmar(EstadoToma.Pospuesta, HoraProgramada);
        toma.Confirmar(EstadoToma.Pospuesta, HoraProgramada.AddMinutes(5));

        Assert.Equal(2, toma.VecesQueVolvioASonar);
        Assert.Throws<TransicionDeEstadoInvalidaException>(
            () => toma.Confirmar(EstadoToma.Pospuesta, HoraProgramada.AddMinutes(10)));

        toma.Confirmar(EstadoToma.Tomada, HoraProgramada.AddMinutes(10));
        Assert.Equal(EstadoToma.Tomada, toma.Estado);
    }

    [Theory]
    [InlineData(EstadoToma.Tomada)]
    [InlineData(EstadoToma.NoTomada)]
    public void Confirmar_CorreccionDeSinConfirmar_SePermite(EstadoToma correccion)
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada);
        MarcarSinConfirmar(toma);

        toma.Confirmar(correccion, HoraProgramada.AddMinutes(12));

        Assert.Equal(correccion, toma.Estado);
    }

    // Todavía no existe en el dominio la operación que marca "Sin confirmar" (la hará el endpoint
    // /revisar-tomas en otra tarea). Para el test se fuerza el estado por reflexión.
    private static void MarcarSinConfirmar(Toma toma)
    {
        typeof(Toma).GetProperty(nameof(Toma.Estado))!.SetValue(toma, EstadoToma.SinConfirmar);
    }
}
