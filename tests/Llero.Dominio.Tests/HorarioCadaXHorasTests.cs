using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;
using Llero.Dominio.Reglas;

namespace Llero.Dominio.Tests;

public class HorarioCadaXHorasTests
{
    // El 5/10/2026 es lunes. El mediodía (12:00 en Argentina) son las 15:00 UTC.
    private static readonly DateOnly Lunes = new(2026, 10, 5);
    private static readonly DateOnly Martes = new(2026, 10, 6);
    private static readonly DateTime LunesMediodia = new(2026, 10, 5, 15, 0, 0, DateTimeKind.Utc);

    private static Medicamento CrearMedicamento(int intervalo = 6, int veces = 4)
    {
        return new Medicamento(
            Guid.NewGuid(),
            TipoMedicamento.Capsula,
            "Amoxicilina",
            "500 mg",
            "#FFFFFF",
            FormaMedicamento.Capsula,
            intervaloHoras: intervalo,
            tomasPorJornada: veces,
            new[] { DayOfWeek.Monday, DayOfWeek.Tuesday },
            new DateOnly(2026, 10, 1),
            fechaFin: null,
            stock: 20,
            umbralReposicion: 4,
            "Cada X horas");
    }

    // La serie de una jornada tal como la genera el pastillero: la primera y después cada intervalo.
    private static List<Toma> Serie(Medicamento medicamento, DateOnly jornada, DateTime primera)
    {
        return Enumerable.Range(1, medicamento.TomasPorJornada!.Value)
            .Select(n => new Toma(medicamento, primera.AddHours(medicamento.IntervaloHoras!.Value * (n - 1)), jornada, ParteDelDia.Mediodia, n))
            .ToList();
    }

    // --- Primera toma de la jornada ---

    [Fact]
    public void PrimeraTomaDeLaJornada_UltimaTomaConTiempo_UsaLaHoraConfigurada()
    {
        var ultima = LunesMediodia.AddHours(-10);

        Assert.Equal(LunesMediodia, HorarioCadaXHoras.PrimeraTomaDeLaJornada(LunesMediodia, ultima, 6));
    }

    [Fact]
    public void PrimeraTomaDeLaJornada_UltimaTomaTardia_UsaUltimaMasIntervalo()
    {
        var ultima = LunesMediodia.AddHours(-4);

        Assert.Equal(LunesMediodia.AddHours(2), HorarioCadaXHoras.PrimeraTomaDeLaJornada(LunesMediodia, ultima, 6));
    }

    // --- Reacomodar ---

    [Fact]
    public void Reacomodar_TomaTardia_MueveLasSiguientesDesdeLaHoraReal()
    {
        var medicamento = CrearMedicamento();
        var tomas = Serie(medicamento, Lunes, LunesMediodia);
        var horaReal = LunesMediodia.AddHours(2);
        tomas[0].RegistrarTomaTardia(horaReal, horaReal);

        var movidas = HorarioCadaXHoras.Reacomodar(tomas[0], tomas.Skip(1));

        Assert.Equal(3, movidas.Count);
        Assert.Equal(horaReal.AddHours(6), tomas[1].FechaHoraProgramada);
        Assert.Equal(horaReal.AddHours(12), tomas[2].FechaHoraProgramada);
        Assert.Equal(horaReal.AddHours(18), tomas[3].FechaHoraProgramada);
    }

    [Fact]
    public void Reacomodar_NoMueveLasQueTienenRespuestaYSigueContandoDesdeEllas()
    {
        var medicamento = CrearMedicamento();
        var tomas = Serie(medicamento, Lunes, LunesMediodia);
        var horaReal = LunesMediodia.AddHours(2);
        tomas[0].RegistrarTomaTardia(horaReal, horaReal);
        tomas[1].MarcarSinConfirmar();

        HorarioCadaXHoras.Reacomodar(tomas[0], tomas.Skip(1));

        // La 2 tiene respuesta: queda donde estaba. La 3 se cuenta desde la hora programada de la 2.
        Assert.Equal(LunesMediodia.AddHours(6), tomas[1].FechaHoraProgramada);
        Assert.Equal(LunesMediodia.AddHours(12), tomas[2].FechaHoraProgramada);
    }

    [Fact]
    public void Reacomodar_TomadaAntes_NuncaAdelantaLasSiguientes()
    {
        var medicamento = CrearMedicamento();
        var tomas = Serie(medicamento, Lunes, LunesMediodia);
        tomas[0].Confirmar(EstadoToma.Tomada, LunesMediodia.AddMinutes(-10));

        var movidas = HorarioCadaXHoras.Reacomodar(tomas[0], tomas.Skip(1));

        Assert.Empty(movidas);
        Assert.Equal(LunesMediodia.AddHours(6), tomas[1].FechaHoraProgramada);
    }

    [Fact]
    public void Reacomodar_UltimaDeLaJornadaTardia_CorreLaJornadaSiguienteSoloLoNecesario()
    {
        // Cada 8 horas, 3 veces: la jornada ocupa 24 h, así que el atraso pasa a la jornada siguiente.
        var medicamento = CrearMedicamento(intervalo: 8, veces: 3);
        var lunes = Serie(medicamento, Lunes, LunesMediodia);
        var martes = Serie(medicamento, Martes, LunesMediodia.AddDays(1));
        var horaReal = lunes[2].FechaHoraProgramada.AddHours(1);
        lunes[2].RegistrarTomaTardia(horaReal, horaReal);

        HorarioCadaXHoras.Reacomodar(lunes[2], martes);

        Assert.Equal(horaReal.AddHours(8), martes[0].FechaHoraProgramada);
        Assert.Equal(horaReal.AddHours(16), martes[1].FechaHoraProgramada);
    }

    [Fact]
    public void Reacomodar_AtrasoQueEntraEnElDescanso_NoCorreLaJornadaSiguiente()
    {
        // Cada 6 horas, 3 veces: quedan 6 h libres hasta la jornada siguiente.
        var medicamento = CrearMedicamento(intervalo: 6, veces: 3);
        var lunes = Serie(medicamento, Lunes, LunesMediodia);
        var martes = Serie(medicamento, Martes, LunesMediodia.AddDays(1));
        var horaReal = lunes[2].FechaHoraProgramada.AddHours(3);
        lunes[2].RegistrarTomaTardia(horaReal, horaReal);

        var movidas = HorarioCadaXHoras.Reacomodar(lunes[2], martes);

        Assert.Empty(movidas);
        Assert.Equal(LunesMediodia.AddDays(1), martes[0].FechaHoraProgramada);
    }

    [Fact]
    public void Reacomodar_DesdeUnaTomaSinRespuesta_LanzaDatoInvalido()
    {
        var tomas = Serie(CrearMedicamento(), Lunes, LunesMediodia);

        Assert.Throws<DatoInvalidoException>(() => HorarioCadaXHoras.Reacomodar(tomas[0], tomas.Skip(1)));
    }

    [Fact]
    public void Reacomodar_TomaDeOtroMedicamento_LanzaDatoInvalidoYNoMueveNada()
    {
        var tomas = Serie(CrearMedicamento(), Lunes, LunesMediodia);
        var otra = Serie(CrearMedicamento(), Lunes, LunesMediodia);
        var horaReal = LunesMediodia.AddHours(2);
        tomas[0].RegistrarTomaTardia(horaReal, horaReal);

        Assert.Throws<DatoInvalidoException>(
            () => HorarioCadaXHoras.Reacomodar(tomas[0], new[] { tomas[1], otra[2] }));
        Assert.Equal(LunesMediodia.AddHours(6), tomas[1].FechaHoraProgramada);
    }

    [Fact]
    public void Reacomodar_TomaAnterior_LanzaDatoInvalido()
    {
        var tomas = Serie(CrearMedicamento(), Lunes, LunesMediodia);
        var horaReal = tomas[2].FechaHoraProgramada.AddHours(1);
        tomas[2].RegistrarTomaTardia(horaReal, horaReal);

        Assert.Throws<DatoInvalidoException>(() => HorarioCadaXHoras.Reacomodar(tomas[2], new[] { tomas[1] }));
    }

    // --- Volver al horario configurado ---

    // Pastillero semanal con el mediodía a las 12:00 y el medicamento en la cajita del lunes.
    private static Pastillero CrearPastillero(Medicamento medicamento)
    {
        var pastillero = new Pastillero(Guid.NewGuid(), "Mi pastillero", DisenoPastillero.RectangularIconos, ModalidadPastillero.Semanal,
            new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Mediodia] = new TimeOnly(12, 0) });
        pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Mediodia, medicamento);
        return pastillero;
    }

    [Fact]
    public void VolverAlHorarioConfigurado_Confirmado_VuelveALaHoraDelMomento()
    {
        var medicamento = CrearMedicamento();
        var pastillero = CrearPastillero(medicamento);
        var corridas = Serie(medicamento, Lunes, LunesMediodia.AddHours(2));

        var movidas = HorarioCadaXHoras.VolverAlHorarioConfigurado(pastillero, corridas, confirmado: true);

        Assert.Equal(4, movidas.Count);
        Assert.Equal(LunesMediodia, corridas[0].FechaHoraProgramada);
        Assert.Equal(LunesMediodia.AddHours(18), corridas[3].FechaHoraProgramada);
    }

    [Fact]
    public void VolverAlHorarioConfigurado_SinConfirmar_LanzaIntervaloMasCortoYNoMueveNada()
    {
        var medicamento = CrearMedicamento();
        var pastillero = CrearPastillero(medicamento);
        var corridas = Serie(medicamento, Lunes, LunesMediodia.AddHours(2));

        Assert.Throws<IntervaloMasCortoException>(
            () => HorarioCadaXHoras.VolverAlHorarioConfigurado(pastillero, corridas, confirmado: false));
        Assert.Equal(LunesMediodia.AddHours(2), corridas[0].FechaHoraProgramada);
    }

    [Fact]
    public void VolverAlHorarioConfigurado_YaEnHorario_NoPideConfirmacion()
    {
        var medicamento = CrearMedicamento();
        var pastillero = CrearPastillero(medicamento);
        var tomas = Serie(medicamento, Lunes, LunesMediodia);

        var movidas = HorarioCadaXHoras.VolverAlHorarioConfigurado(pastillero, tomas, confirmado: false);

        Assert.Empty(movidas);
    }

    [Fact]
    public void VolverAlHorarioConfigurado_NoMueveLasQueTienenRespuesta()
    {
        var medicamento = CrearMedicamento();
        var pastillero = CrearPastillero(medicamento);
        var corridas = Serie(medicamento, Lunes, LunesMediodia.AddHours(2));
        corridas[0].MarcarSinConfirmar();

        HorarioCadaXHoras.VolverAlHorarioConfigurado(pastillero, corridas, confirmado: true);

        Assert.Equal(LunesMediodia.AddHours(2), corridas[0].FechaHoraProgramada);
        Assert.Equal(LunesMediodia.AddHours(6), corridas[1].FechaHoraProgramada);
    }

    [Fact]
    public void VolverAlHorarioConfigurado_MedicamentoQueNoEstaEnElPastillero_LanzaDatoInvalido()
    {
        var pastillero = CrearPastillero(CrearMedicamento());
        var deOtro = Serie(CrearMedicamento(), Lunes, LunesMediodia.AddHours(2));

        Assert.Throws<DatoInvalidoException>(
            () => HorarioCadaXHoras.VolverAlHorarioConfigurado(pastillero, deOtro, confirmado: true));
    }

    [Fact]
    public void HorasDeLaJornada_Cada8HorasDesdeLas6_DevuelveLas6Las14YLas22()
    {
        var horas = HorarioCadaXHoras.HorasDeLaJornada(new TimeOnly(6, 0), 8, 3);

        Assert.Equal([new TimeOnly(6, 0), new TimeOnly(14, 0), new TimeOnly(22, 0)], horas);
    }

    [Fact]
    public void HorasDeLaJornada_PasaDeMedianoche_DaLaVuelta()
    {
        // 18:00 cada 8 horas: la última es a las 02:00 de la madrugada, pero sigue siendo de la misma jornada.
        var horas = HorarioCadaXHoras.HorasDeLaJornada(new TimeOnly(18, 0), 8, 2);

        Assert.Equal([new TimeOnly(18, 0), new TimeOnly(2, 0)], horas);
    }
}
