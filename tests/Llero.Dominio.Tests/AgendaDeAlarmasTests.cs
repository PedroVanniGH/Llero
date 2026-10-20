using Llero.Dominio.Entidades;
using Llero.Dominio.Reglas;

namespace Llero.Dominio.Tests;

public class AgendaDeAlarmasTests
{
    private static readonly DateTime Ocho = new(2026, 10, 5, 11, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Antes = Ocho.AddHours(-1);
    private static readonly ConfiguracionAlarma DeFabrica = new("usuario-1");

    private static TomaParaAlarma Pendiente(DateTime hora) => new(Guid.NewGuid(), hora, EstadoToma.Pendiente, null);

    [Fact]
    public void Planificar_UnaToma_ProgramaDosSonidos()
    {
        var toma = Pendiente(Ocho);

        var alarmas = AgendaDeAlarmas.Planificar([toma], DeFabrica, Antes);

        Assert.Equal(2, alarmas.Count);
        Assert.Equal(new[] { Ocho, Ocho.AddMinutes(6) }, alarmas.Select(a => a.Hora));
        Assert.Equal(new[] { 1, 2 }, alarmas.Select(a => a.NumeroDeSonido));
        Assert.All(alarmas, a => Assert.Equal(toma.TomaId, Assert.Single(a.TomaIds)));
    }

    [Fact]
    public void Planificar_TomasALaMismaHora_SeAgrupanEnUnaAlarma()
    {
        var primera = Pendiente(Ocho);
        var segunda = Pendiente(Ocho);

        var alarmas = AgendaDeAlarmas.Planificar([primera, segunda], DeFabrica, Antes);

        Assert.Equal(2, alarmas.Count);
        Assert.All(alarmas, a => Assert.Equal(2, a.TomaIds.Count));
    }

    [Fact]
    public void Planificar_TomasAHorasDistintas_SonAlarmasSeparadasYOrdenadas()
    {
        var tarde = Pendiente(Ocho.AddHours(5));
        var temprano = Pendiente(Ocho);

        var alarmas = AgendaDeAlarmas.Planificar([tarde, temprano], DeFabrica, Antes);

        Assert.Equal(4, alarmas.Count);
        Assert.Equal(temprano.TomaId, alarmas[0].TomaIds[0]);
        Assert.Equal(tarde.TomaId, alarmas[3].TomaIds[0]);
    }

    [Theory]
    [InlineData(EstadoToma.Tomada)]
    [InlineData(EstadoToma.NoTomada)]
    [InlineData(EstadoToma.SinConfirmar)]
    public void Planificar_TomaConRespuesta_NoSuena(EstadoToma estado)
    {
        var toma = new TomaParaAlarma(Guid.NewGuid(), Ocho, estado, Ocho);

        Assert.Empty(AgendaDeAlarmas.Planificar([toma], DeFabrica, Antes));
    }

    [Fact]
    public void Planificar_Pospuesta_SuenaDespuesDeLaEspera()
    {
        var respuesta = Ocho.AddMinutes(1);
        var toma = new TomaParaAlarma(Guid.NewGuid(), Ocho, EstadoToma.Pospuesta, respuesta);

        var alarmas = AgendaDeAlarmas.Planificar([toma], DeFabrica, respuesta);

        // "Ahora la tomo" espera 5 minutos; si no responde, vuelve a sonar 6 minutos después.
        Assert.Equal(new[] { respuesta.AddMinutes(5), respuesta.AddMinutes(11) }, alarmas.Select(a => a.Hora));
    }

    [Fact]
    public void Planificar_SonidoQueYaPaso_NoSeProgramaPeroElSegundoSi()
    {
        var toma = Pendiente(Ocho);

        var alarmas = AgendaDeAlarmas.Planificar([toma], DeFabrica, Ocho.AddMinutes(2));

        var alarma = Assert.Single(alarmas);
        Assert.Equal(2, alarma.NumeroDeSonido);
        Assert.Equal(Ocho.AddMinutes(6), alarma.Hora);
    }

    [Fact]
    public void Planificar_SonidoQueDeberiaEstarSonando_SuenaAhora()
    {
        // Suena 1 minuto desde las 8:00; la App sincroniza a las 8:00:40, mientras debería estar sonando.
        var toma = Pendiente(Ocho);
        var ahora = Ocho.AddSeconds(40);

        var alarmas = AgendaDeAlarmas.Planificar([toma], DeFabrica, ahora);

        Assert.Equal(2, alarmas.Count);
        Assert.Equal(ahora, alarmas[0].Hora);
        Assert.Equal(1, alarmas[0].NumeroDeSonido);
        Assert.Equal(Ocho.AddMinutes(6), alarmas[1].Hora);
    }

    [Fact]
    public void Planificar_SegundoSonidoQueDeberiaEstarSonando_SuenaAhora()
    {
        var toma = Pendiente(Ocho);
        var ahora = Ocho.AddMinutes(6).AddSeconds(30);

        var alarma = Assert.Single(AgendaDeAlarmas.Planificar([toma], DeFabrica, ahora));

        Assert.Equal(ahora, alarma.Hora);
        Assert.Equal(2, alarma.NumeroDeSonido);
    }

    [Fact]
    public void Planificar_SonidoQueTerminoJusto_NoVuelveASonar()
    {
        // A las 8:01 el primer sonido (de 1 minuto) ya terminó: queda solo el segundo.
        var alarma = Assert.Single(AgendaDeAlarmas.Planificar([Pendiente(Ocho)], DeFabrica, Ocho.AddMinutes(1)));

        Assert.Equal(2, alarma.NumeroDeSonido);
    }

    [Fact]
    public void Planificar_UsaLaConfiguracionDelUsuario()
    {
        var configuracion = new ConfiguracionAlarma("usuario-1");
        configuracion.Cambiar(minutosQueSuena: 2, minutosParaVolverASonar: 10, minutosDeEsperaAlPosponer: 5);

        var alarmas = AgendaDeAlarmas.Planificar([Pendiente(Ocho)], configuracion, Antes);

        Assert.Equal(Ocho.AddMinutes(12), alarmas[1].Hora);
    }

    [Fact]
    public void Planificar_SinTomas_DevuelveListaVacia()
    {
        Assert.Empty(AgendaDeAlarmas.Planificar([], DeFabrica, Antes));
    }
}
