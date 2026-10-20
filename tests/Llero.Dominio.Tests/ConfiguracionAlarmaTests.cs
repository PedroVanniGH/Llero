using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class ConfiguracionAlarmaTests
{
    [Fact]
    public void NuevaConfiguracion_TieneLosValoresDeLaEspecificacion()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");

        Assert.Equal("usuario-1", configuracion.UsuarioId);
        Assert.Equal(1, configuracion.MinutosQueSuena);
        Assert.Equal(5, configuracion.MinutosParaVolverASonar);
        Assert.Equal(5, configuracion.MinutosDeEsperaAlPosponer);
    }

    [Fact]
    public void NuevaConfiguracion_SinUsuario_LanzaDatoInvalido()
    {
        Assert.Throws<DatoInvalidoException>(() => new ConfiguracionAlarma(" "));
    }

    [Fact]
    public void Cambiar_ValoresValidos_LosGuarda()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");

        configuracion.Cambiar(minutosQueSuena: 2, minutosParaVolverASonar: 10, minutosDeEsperaAlPosponer: 15);

        Assert.Equal(2, configuracion.MinutosQueSuena);
        Assert.Equal(10, configuracion.MinutosParaVolverASonar);
        Assert.Equal(15, configuracion.MinutosDeEsperaAlPosponer);
    }

    [Theory]
    [InlineData(0, 5, 5)]
    [InlineData(6, 5, 5)]
    [InlineData(1, 0, 5)]
    [InlineData(1, 31, 5)]
    [InlineData(1, 5, 0)]
    [InlineData(1, 5, 31)]
    public void Cambiar_FueraDeRango_LanzaDatoInvalidoYNoCambiaNada(int suena, int volver, int posponer)
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");

        Assert.Throws<DatoInvalidoException>(() => configuracion.Cambiar(suena, volver, posponer));
        Assert.Equal(1, configuracion.MinutosQueSuena);
        Assert.Equal(5, configuracion.MinutosParaVolverASonar);
        Assert.Equal(5, configuracion.MinutosDeEsperaAlPosponer);
    }

    // --- Circuito de la alarma ---

    private static readonly DateTime Programada = new(2026, 10, 5, 11, 0, 0, DateTimeKind.Utc);

    private static Toma CrearToma()
    {
        var medicamento = new Medicamento(
            Guid.NewGuid(),
            TipoMedicamento.Pastilla,
            "Ibuprofeno",
            "400 mg",
            "#FF8800",
            FormaMedicamento.Redonda,
            intervaloHoras: null,
            tomasPorJornada: null,
            new[] { DayOfWeek.Monday },
            new DateOnly(2026, 10, 1),
            fechaFin: null,
            stock: 10,
            umbralReposicion: 2,
            "");

        return new Toma(medicamento, Programada, new DateOnly(2026, 10, 5), ParteDelDia.Manana, 1);
    }

    [Fact]
    public void SegundoSonidoDesde_EsDespuesDeSonarYEsperar()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");

        // Suena 1 minuto y espera 5 para volver a sonar.
        Assert.Equal(Programada.AddMinutes(6), configuracion.SegundoSonidoDesde(Programada));
    }

    [Fact]
    public void VencimientoDesde_EsAlTerminarElSegundoSonido()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");

        // 1 (primer sonido) + 5 (espera) + 1 (segundo sonido).
        Assert.Equal(Programada.AddMinutes(7), configuracion.VencimientoDesde(Programada));
    }

    [Fact]
    public void VencimientoDe_Pendiente_CuentaDesdeLaHoraProgramada()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");
        configuracion.Cambiar(minutosQueSuena: 2, minutosParaVolverASonar: 10, minutosDeEsperaAlPosponer: 15);

        Assert.Equal(Programada.AddMinutes(14), configuracion.VencimientoDe(CrearToma()));
    }

    [Fact]
    public void VencimientoDe_Pospuesta_CuentaDesdeQueVuelveASonar()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");
        var toma = CrearToma();
        var respuesta = Programada.AddMinutes(1);
        toma.Confirmar(EstadoToma.Pospuesta, respuesta);

        // Vuelve a sonar 5 minutos después de "Ahora la tomo" y desde ahí sigue el circuito de 7 minutos.
        Assert.Equal(respuesta.AddMinutes(12), configuracion.VencimientoDe(toma));
    }

    [Theory]
    [InlineData(EstadoToma.Tomada)]
    [InlineData(EstadoToma.NoTomada)]
    public void VencimientoDe_ConRespuesta_EsNull(EstadoToma estado)
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");
        var toma = CrearToma();
        toma.Confirmar(estado, Programada);

        Assert.Null(configuracion.VencimientoDe(toma));
    }

    [Fact]
    public void VencimientoDe_SinToma_LanzaDatoInvalido()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");

        Assert.Throws<DatoInvalidoException>(() => configuracion.VencimientoDe(null!));
    }
}
