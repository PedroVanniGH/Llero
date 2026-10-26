using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class PastilleroTests
{
    // Hora de ejemplo para cada parte del día.
    private static TimeOnly Hora(ParteDelDia parte) => parte switch
    {
        ParteDelDia.Manana => new TimeOnly(8, 0),
        ParteDelDia.Mediodia => new TimeOnly(13, 0),
        ParteDelDia.Tarde => new TimeOnly(18, 0),
        _ => new TimeOnly(21, 0)
    };

    private static Pastillero CrearPastillero(ModalidadPastillero modalidad, params ParteDelDia[] partes)
    {
        return new Pastillero(Guid.NewGuid(), "Mi pastillero", DisenoPastillero.RectangularIconos, modalidad, partes.ToDictionary(parte => parte, Hora));
    }

    private static Medicamento CrearMedicamento(string nombre = "Ibuprofeno", DateOnly? fechaFin = null)
    {
        return new Medicamento(
            Guid.NewGuid(),
            TipoMedicamento.Pastilla,
            nombre,
            "400 mg",
            "#FF8800",
            FormaMedicamento.Redonda,
            intervaloHoras: null,
            tomasPorJornada: null,
            new[] { DayOfWeek.Monday },
            new DateOnly(2026, 10, 1),
            fechaFin,
            stock: 10,
            umbralReposicion: 3,
            "Tomar con comida");
    }

    // Pastillero semanal de mañana y noche con un medicamento cargado en el primer casillero.
    private static Pastillero CrearPastilleroConMedicamento()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        pastillero.Casilleros[0].AgregarMedicamento(CrearMedicamento());
        return pastillero;
    }

    [Fact]
    public void Constructor_AsignaIdentidadPersistenteAlPastilleroYSusMomentos()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        Assert.NotEqual(Guid.Empty, pastillero.Id);
        Assert.All(pastillero.Momentos, momento => Assert.Equal(pastillero.Id, momento.PastilleroId));
        Assert.All(pastillero.Casilleros, casillero =>
        {
            Assert.Equal(pastillero.Id, casillero.PastilleroId);
            Assert.Equal(casillero.Momento.Id, casillero.MomentoId);
        });
    }

    [Fact]
    public void Constructor_Semanal_ArmaUnCasilleroPorDiaYMomento()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        Assert.Equal(14, pastillero.Casilleros.Count);
    }

    [Fact]
    public void Constructor_Diario_ArmaUnCasilleroPorMomento()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Diario, ParteDelDia.Manana, ParteDelDia.Noche);

        Assert.Equal(2, pastillero.Casilleros.Count);
        Assert.All(pastillero.Casilleros, c => Assert.Null(c.Dia));
    }

    [Fact]
    public void Constructor_SinMomentos_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(() => CrearPastillero(ModalidadPastillero.Semanal));
    }

    [Fact]
    public void Constructor_SinPerfil_LanzaExcepcion()
    {
        var horas = new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new TimeOnly(8, 0) };

        Assert.Throws<DatoInvalidoException>(
            () => new Pastillero(Guid.Empty, "Mi pastillero", DisenoPastillero.Tiras, ModalidadPastillero.Semanal, horas));
    }

    [Fact]
    public void Constructor_GuardaElPerfilDueno()
    {
        var perfilId = Guid.NewGuid();
        var horas = new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new TimeOnly(8, 0) };

        var pastillero = new Pastillero(perfilId, "Mi pastillero", DisenoPastillero.Tiras, ModalidadPastillero.Semanal, horas);

        Assert.Equal(perfilId, pastillero.PerfilId);
    }

    [Fact]
    public void Constructor_SinDiccionarioDeHoras_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(
            () => new Pastillero(Guid.NewGuid(), "Mi pastillero", DisenoPastillero.Tiras, ModalidadPastillero.Semanal, null!));
    }

    [Fact]
    public void Constructor_UsaLaHoraDeCadaParteDelDia()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        Assert.Equal(new TimeOnly(8, 0), pastillero.Momentos[0].HoraConfigurada);
        Assert.Equal(new TimeOnly(21, 0), pastillero.Momentos[1].HoraConfigurada);
    }

    [Fact]
    public void Constructor_GuardaElDiseno()
    {
        var horas = new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new TimeOnly(8, 0) };
        var pastillero = new Pastillero(Guid.NewGuid(), "Mi pastillero", DisenoPastillero.Tiras, ModalidadPastillero.Semanal, horas);

        Assert.Equal(DisenoPastillero.Tiras, pastillero.Diseno);
    }

    [Fact]
    public void Constructor_OrdenaLosMomentosDeLaMananaALaNoche()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Noche, ParteDelDia.Manana, ParteDelDia.Tarde);

        Assert.Equal(
            new[] { ParteDelDia.Manana, ParteDelDia.Tarde, ParteDelDia.Noche },
            pastillero.Momentos.Select(m => m.Parte));
    }

    [Fact]
    public void TieneMedicamentos_PastilleroVacio_DevuelveFalse()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);

        Assert.False(pastillero.TieneMedicamentos);
    }

    [Fact]
    public void TieneMedicamentos_ConUnMedicamentoCargado_DevuelveTrue()
    {
        var pastillero = CrearPastilleroConMedicamento();

        Assert.True(pastillero.TieneMedicamentos);
    }

    [Fact]
    public void CambiarDiseno_ConMedicamentos_CambiaElDiseno()
    {
        var pastillero = CrearPastilleroConMedicamento();

        pastillero.CambiarDiseno(DisenoPastillero.RectangularTexto);

        Assert.Equal(DisenoPastillero.RectangularTexto, pastillero.Diseno);
    }

    [Fact]
    public void CambiarHora_CambiaLaHoraEnTodosLosCasillerosDeEseMomento()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        pastillero.CambiarHora(ParteDelDia.Manana, new TimeOnly(7, 30));

        var casillerosManana = pastillero.Casilleros.Where(c => c.Momento.Parte == ParteDelDia.Manana).ToList();
        Assert.Equal(7, casillerosManana.Count);
        Assert.All(casillerosManana, c => Assert.Equal(new TimeOnly(7, 30), c.Momento.HoraConfigurada));
    }

    [Fact]
    public void CambiarHora_ConMedicamentos_SePermite()
    {
        var pastillero = CrearPastilleroConMedicamento();

        pastillero.CambiarHora(ParteDelDia.Noche, new TimeOnly(22, 0));

        Assert.Equal(new TimeOnly(22, 0), pastillero.Momentos.Single(m => m.Parte == ParteDelDia.Noche).HoraConfigurada);
    }

    [Fact]
    public void CambiarHora_MomentoQueNoEsta_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);

        Assert.Throws<DatoInvalidoException>(() => pastillero.CambiarHora(ParteDelDia.Noche, new TimeOnly(22, 0)));
    }

    [Fact]
    public void AgregarMomento_PastilleroVacio_RearmaCasillerosEnOrden()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        pastillero.AgregarMomento(ParteDelDia.Mediodia, Hora(ParteDelDia.Mediodia));

        Assert.Equal(21, pastillero.Casilleros.Count);
        Assert.Equal(
            new[] { ParteDelDia.Manana, ParteDelDia.Mediodia, ParteDelDia.Noche },
            pastillero.Momentos.Select(m => m.Parte));
    }

    [Fact]
    public void AgregarMomento_ConservaLosMomentosQueYaEstaban()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);
        var manana = pastillero.Momentos[0];

        pastillero.AgregarMomento(ParteDelDia.Noche, Hora(ParteDelDia.Noche));

        Assert.Same(manana, pastillero.Momentos[0]);
    }

    [Fact]
    public void AgregarMomento_Repetido_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);

        Assert.Throws<DatoInvalidoException>(() => pastillero.AgregarMomento(ParteDelDia.Manana, Hora(ParteDelDia.Manana)));
    }

    [Fact]
    public void AgregarMomento_ConCuatroMomentos_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Mediodia, ParteDelDia.Tarde, ParteDelDia.Noche);

        // Ya están los 4 momentos posibles: agregar cualquiera es repetido o supera el máximo.
        Assert.Throws<DatoInvalidoException>(() => pastillero.AgregarMomento(ParteDelDia.Tarde, Hora(ParteDelDia.Tarde)));
        Assert.Equal(4, pastillero.Momentos.Count);
    }

    [Fact]
    public void AgregarMomento_ConMedicamentos_LanzaExcepcionYNoCambiaNada()
    {
        var pastillero = CrearPastilleroConMedicamento();

        Assert.Throws<PastilleroConMedicamentosException>(() => pastillero.AgregarMomento(ParteDelDia.Mediodia, Hora(ParteDelDia.Mediodia)));
        Assert.Equal(2, pastillero.Momentos.Count);
        Assert.Equal(14, pastillero.Casilleros.Count);
        Assert.True(pastillero.TieneMedicamentos);
    }

    [Fact]
    public void QuitarMomento_PastilleroVacio_RearmaCasilleros()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        pastillero.QuitarMomento(ParteDelDia.Noche);

        Assert.Equal(7, pastillero.Casilleros.Count);
        Assert.All(pastillero.Casilleros, c => Assert.Equal(ParteDelDia.Manana, c.Momento.Parte));
    }

    [Fact]
    public void QuitarMomento_ElUnico_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);

        Assert.Throws<DatoInvalidoException>(() => pastillero.QuitarMomento(ParteDelDia.Manana));
    }

    [Fact]
    public void QuitarMomento_QueNoEsta_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        Assert.Throws<DatoInvalidoException>(() => pastillero.QuitarMomento(ParteDelDia.Tarde));
    }

    [Fact]
    public void QuitarMomento_ConMedicamentos_LanzaExcepcionYNoCambiaNada()
    {
        var pastillero = CrearPastilleroConMedicamento();

        Assert.Throws<PastilleroConMedicamentosException>(() => pastillero.QuitarMomento(ParteDelDia.Noche));
        Assert.Equal(2, pastillero.Momentos.Count);
        Assert.Equal(14, pastillero.Casilleros.Count);
    }

    [Fact]
    public void CambiarModalidad_PastilleroVacio_RearmaCasilleros()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        pastillero.CambiarModalidad(ModalidadPastillero.Diario);

        Assert.Equal(ModalidadPastillero.Diario, pastillero.Modalidad);
        Assert.Equal(2, pastillero.Casilleros.Count);
    }

    [Fact]
    public void CambiarModalidad_ConMedicamentos_LanzaExcepcionYNoCambiaNada()
    {
        var pastillero = CrearPastilleroConMedicamento();

        Assert.Throws<PastilleroConMedicamentosException>(() => pastillero.CambiarModalidad(ModalidadPastillero.Diario));
        Assert.Equal(ModalidadPastillero.Semanal, pastillero.Modalidad);
        Assert.Equal(14, pastillero.Casilleros.Count);
    }

    [Fact]
    public void CambiarModalidad_LaMismaConMedicamentos_NoHaceNada()
    {
        var pastillero = CrearPastilleroConMedicamento();

        pastillero.CambiarModalidad(ModalidadPastillero.Semanal);

        Assert.True(pastillero.TieneMedicamentos);
    }

    [Fact]
    public void CambiarForma_DespuesDeVaciarElPastillero_SePermite()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = CrearMedicamento();
        pastillero.Casilleros[0].AgregarMedicamento(medicamento);

        pastillero.Casilleros[0].QuitarMedicamento(medicamento);
        pastillero.QuitarMomento(ParteDelDia.Noche);

        Assert.Equal(7, pastillero.Casilleros.Count);
    }

    // El 5/10/2026 es lunes. El medicamento de prueba está configurado solo para los lunes.
    private static readonly DateOnly Lunes = new(2026, 10, 5);

    // Busca la cajita de un día y momento. En el diario el día es null.
    private static Casillero Cajita(Pastillero pastillero, DayOfWeek? dia, ParteDelDia parte)
    {
        return pastillero.Casilleros.First(c => c.Dia == dia && c.Momento.Parte == parte);
    }

    [Fact]
    public void GenerarTomas_Semanal_SoloDevuelveLasDeEseDiaConLaHoraDelMomento()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = CrearMedicamento();
        Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Noche).AgregarMedicamento(medicamento);
        Cajita(pastillero, DayOfWeek.Wednesday, ParteDelDia.Manana).AgregarMedicamento(medicamento);

        var tomas = pastillero.GenerarTomas(Lunes);

        var toma = Assert.Single(tomas);
        Assert.Same(medicamento, toma.Medicamento);
        // 21:00 en Argentina es 00:00 UTC del día siguiente, pero la jornada sigue siendo el lunes.
        Assert.Equal(new DateTime(2026, 10, 6, 0, 0, 0, DateTimeKind.Utc), toma.FechaHoraProgramada);
        Assert.Equal(DateTimeKind.Utc, toma.FechaHoraProgramada.Kind);
        Assert.Equal(Lunes, toma.Jornada);
        Assert.Equal(EstadoToma.Pendiente, toma.Estado);
    }

    [Fact]
    public void GenerarTomas_HoraFija_GuardaJornadaParteDelDiaYNumeroUno()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = CrearMedicamento();
        Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Manana).AgregarMedicamento(medicamento);
        Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Noche).AgregarMedicamento(medicamento);

        var tomas = pastillero.GenerarTomas(Lunes);

        // Mismo medicamento a la mañana y a la noche: se distinguen por la parte del día.
        Assert.Equal(2, tomas.Count);
        Assert.All(tomas, t => Assert.Equal(Lunes, t.Jornada));
        Assert.All(tomas, t => Assert.Equal(1, t.NumeroDeToma));
        Assert.Contains(tomas, t => t.ParteDelDia == ParteDelDia.Manana);
        Assert.Contains(tomas, t => t.ParteDelDia == ParteDelDia.Noche);
    }

    [Fact]
    public void GenerarTomas_CajitaDeUnDiaQueNoEsDelMedicamento_IgualGeneraLaToma()
    {
        // Manda la cajita: el medicamento es de los lunes, pero el usuario lo puso el martes.
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);
        Cajita(pastillero, DayOfWeek.Tuesday, ParteDelDia.Manana).AgregarMedicamento(CrearMedicamento());

        var tomas = pastillero.GenerarTomas(Lunes.AddDays(1));

        Assert.Single(tomas);
    }

    [Fact]
    public void GenerarTomas_Diario_DevuelveLasMismasTomasCualquierDia()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Diario, ParteDelDia.Manana);
        Cajita(pastillero, null, ParteDelDia.Manana).AgregarMedicamento(CrearMedicamento());

        Assert.Single(pastillero.GenerarTomas(Lunes));
        Assert.Single(pastillero.GenerarTomas(Lunes.AddDays(2)));
    }

    [Fact]
    public void GenerarTomas_VariasPastillasEnLaMismaCajita_DevuelveUnaTomaPorCadaUna()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);
        var cajita = Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Manana);
        cajita.AgregarMedicamento(CrearMedicamento("Ibuprofeno"));
        cajita.AgregarMedicamento(CrearMedicamento("Paracetamol"));

        Assert.Equal(2, pastillero.GenerarTomas(Lunes).Count);
    }

    [Fact]
    public void GenerarTomas_MedicamentoVencido_NoGeneraToma()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);
        var vencido = CrearMedicamento(fechaFin: Lunes.AddDays(-1));
        Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Manana).AgregarMedicamento(vencido);

        Assert.Empty(pastillero.GenerarTomas(Lunes));
    }

    [Fact]
    public void GenerarTomas_DespuesDeCambiarLaHora_UsaLaHoraNueva()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);
        Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Manana).AgregarMedicamento(CrearMedicamento());

        pastillero.CambiarHora(ParteDelDia.Manana, new TimeOnly(9, 30));

        var toma = Assert.Single(pastillero.GenerarTomas(Lunes));
        Assert.Equal(new DateTime(2026, 10, 5, 12, 30, 0, DateTimeKind.Utc), toma.FechaHoraProgramada);
    }

    [Fact]
    public void GenerarTomas_PastilleroVacio_DevuelveListaVacia()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        Assert.Empty(pastillero.GenerarTomas(Lunes));
    }

    // Cada 6 horas, 4 veces por jornada. Con fechaFin se prueba la vigencia.
    private static Medicamento CrearMedicamentoCadaXHoras(DateOnly? fechaFin = null)
    {
        return new Medicamento(
            Guid.NewGuid(),
            TipoMedicamento.Capsula,
            "Amoxicilina",
            "500 mg",
            "#FFFFFF",
            FormaMedicamento.Capsula,
            intervaloHoras: 6,
            tomasPorJornada: 4,
            new[] { DayOfWeek.Monday },
            new DateOnly(2026, 10, 1),
            fechaFin,
            stock: 20,
            umbralReposicion: 4,
            "Cada 6 horas");
    }

    // Pastillero semanal con el momento del mediodía a las 12:00 y la amoxicilina en la cajita del lunes.
    private static Pastillero CrearPastilleroCadaXHoras(Medicamento medicamento)
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Mediodia);
        pastillero.CambiarHora(ParteDelDia.Mediodia, new TimeOnly(12, 0));
        Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Mediodia).AgregarMedicamento(medicamento);
        return pastillero;
    }

    [Fact]
    public void GenerarTomas_CadaXHoras_GeneraLaSerieDeLaJornadaSeparadaPorElIntervalo()
    {
        var pastillero = CrearPastilleroCadaXHoras(CrearMedicamentoCadaXHoras());

        var tomas = pastillero.GenerarTomas(Lunes);

        // 12, 18, 00 y 06 en Argentina = 15, 21, 03 y 09 en UTC. Las dos últimas caen el martes.
        Assert.Equal(4, tomas.Count);
        Assert.Equal(new[] { 1, 2, 3, 4 }, tomas.Select(t => t.NumeroDeToma));
        Assert.Equal(
            new[]
            {
                new DateTime(2026, 10, 5, 15, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 10, 5, 21, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 10, 6, 3, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 10, 6, 9, 0, 0, DateTimeKind.Utc)
            },
            tomas.Select(t => t.FechaHoraProgramada));
    }

    [Fact]
    public void GenerarTomas_CadaXHoras_LasQueCaenAlDiaSiguienteSiguenSiendoDeLaJornada()
    {
        var pastillero = CrearPastilleroCadaXHoras(CrearMedicamentoCadaXHoras());

        var tomas = pastillero.GenerarTomas(Lunes);

        Assert.All(tomas, t => Assert.Equal(Lunes, t.Jornada));
        Assert.All(tomas, t => Assert.Equal(ParteDelDia.Mediodia, t.ParteDelDia));
    }

    [Fact]
    public void GenerarTomas_CadaXHoras_TerminaElDiaDeLaJornada_GeneraTodaLaSerie()
    {
        // La vigencia se mira con la fecha de la jornada: si termina el lunes, las del martes de madrugada igual se generan.
        var pastillero = CrearPastilleroCadaXHoras(CrearMedicamentoCadaXHoras(fechaFin: Lunes));

        Assert.Equal(4, pastillero.GenerarTomas(Lunes).Count);
    }

    [Fact]
    public void GenerarTomas_CadaXHorasYHoraFijaEnLaMismaCajita_GeneraLaSerieYUnaSola()
    {
        var pastillero = CrearPastilleroCadaXHoras(CrearMedicamentoCadaXHoras());
        var ibuprofeno = CrearMedicamento();
        Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Mediodia).AgregarMedicamento(ibuprofeno);

        var tomas = pastillero.GenerarTomas(Lunes);

        Assert.Equal(5, tomas.Count);
        var tomaDelIbuprofeno = Assert.Single(tomas, t => t.Medicamento == ibuprofeno);
        Assert.Equal(1, tomaDelIbuprofeno.NumeroDeToma);
    }

    // El mediodía del lunes (12:00 en Argentina) son las 15:00 UTC.
    private static readonly DateTime LunesMediodiaUtc = new(2026, 10, 5, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void GenerarTomas_CadaXHorasConUltimaTomaTardia_EmpiezaUnIntervaloDespues()
    {
        var medicamento = CrearMedicamentoCadaXHoras();
        var pastillero = CrearPastilleroCadaXHoras(medicamento);
        var ultimas = new Dictionary<Guid, DateTime> { [medicamento.Id] = LunesMediodiaUtc.AddHours(-4) };

        var tomas = pastillero.GenerarTomas(Lunes, ultimas);

        Assert.Equal(LunesMediodiaUtc.AddHours(2), tomas[0].FechaHoraProgramada);
        Assert.Equal(LunesMediodiaUtc.AddHours(8), tomas[1].FechaHoraProgramada);
    }

    [Fact]
    public void GenerarTomas_CadaXHorasConUltimaTomaConTiempo_EmpiezaALaHoraConfigurada()
    {
        var medicamento = CrearMedicamentoCadaXHoras();
        var pastillero = CrearPastilleroCadaXHoras(medicamento);
        var ultimas = new Dictionary<Guid, DateTime> { [medicamento.Id] = LunesMediodiaUtc.AddHours(-12) };

        var tomas = pastillero.GenerarTomas(Lunes, ultimas);

        Assert.Equal(LunesMediodiaUtc, tomas[0].FechaHoraProgramada);
    }

    [Fact]
    public void GenerarTomas_HoraFija_IgnoraLaUltimaToma()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Mediodia);
        pastillero.CambiarHora(ParteDelDia.Mediodia, new TimeOnly(12, 0));
        var medicamento = CrearMedicamento();
        pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Mediodia, medicamento);
        var ultimas = new Dictionary<Guid, DateTime> { [medicamento.Id] = LunesMediodiaUtc.AddHours(-1) };

        var toma = Assert.Single(pastillero.GenerarTomas(Lunes, ultimas));

        Assert.Equal(LunesMediodiaUtc, toma.FechaHoraProgramada);
    }

    [Fact]
    public void HoraConfiguradaDe_DevuelveLaHoraDelMomentoMasLosIntervalos()
    {
        var medicamento = CrearMedicamentoCadaXHoras();
        var pastillero = CrearPastilleroCadaXHoras(medicamento);
        var tercera = new Toma(medicamento, LunesMediodiaUtc.AddHours(15), Lunes, ParteDelDia.Mediodia, 3);

        Assert.Equal(LunesMediodiaUtc.AddHours(12), pastillero.HoraConfiguradaDe(tercera));
    }

    [Fact]
    public void AgregarMedicamento_LoPoneEnLaCajitaDeEseDiaYMomento()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = CrearMedicamento();

        pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Noche, medicamento);

        Assert.Contains(medicamento, Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Noche).Medicamentos);
        Assert.Single(pastillero.Casilleros, c => c.Medicamentos.Count > 0);
    }

    [Fact]
    public void AgregarMedicamento_MomentoQueNoEsta_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana);

        Assert.Throws<DatoInvalidoException>(() =>
            pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Noche, CrearMedicamento()));
    }

    [Fact]
    public void AgregarMedicamento_CadaXHorasEnOtraCajitaDelMismoDia_LanzaExcepcionYNoLoAgrega()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = CrearMedicamentoCadaXHoras();
        pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Manana, medicamento);

        Assert.Throws<DatoInvalidoException>(() =>
            pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Noche, medicamento));
        Assert.Empty(Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Noche).Medicamentos);
    }

    [Fact]
    public void AgregarMedicamento_CadaXHorasEnOtraCajitaDelMismoDia_ExplicaDondeEstaYLasHorasQueArma()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = CrearMedicamentoCadaXHoras(); // cada 6 horas, 4 tomas; la mañana es a las 08:00
        pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Manana, medicamento);

        var error = Assert.Throws<DatoInvalidoException>(() =>
            pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Noche, medicamento));

        Assert.Contains("ya está en la cajita del lunes a la mañana", error.Message);
        Assert.Contains("08:00, 14:00, 20:00 y 02:00", error.Message);
    }

    [Fact]
    public void AgregarMedicamento_CadaXHorasConMismoIdEnOtraInstancia_RechazaOtraCajitaDelDia()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var original = CrearMedicamentoCadaXHoras();
        var recargado = CrearMedicamentoCadaXHoras();
        // Simula dos materializaciones del mismo registro, sin depender de EF en el dominio.
        typeof(Medicamento).GetProperty(nameof(Medicamento.Id))!.SetValue(recargado, original.Id);
        pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Manana, original);

        Assert.Throws<DatoInvalidoException>(() =>
            pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Noche, recargado));
        Assert.Empty(Cajita(pastillero, DayOfWeek.Monday, ParteDelDia.Noche).Medicamentos);
    }

    [Fact]
    public void AgregarMedicamento_CadaXHorasEnCajitasDeDistintosDias_SePermite()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = CrearMedicamentoCadaXHoras();

        pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Manana, medicamento);
        pastillero.AgregarMedicamento(DayOfWeek.Tuesday, ParteDelDia.Noche, medicamento);

        Assert.Equal(2, pastillero.Casilleros.Count(c => c.Medicamentos.Contains(medicamento)));
    }

    [Fact]
    public void AgregarMedicamento_HoraFijaEnDosCajitasDelMismoDia_SePermite()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = CrearMedicamento();

        pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Manana, medicamento);
        pastillero.AgregarMedicamento(DayOfWeek.Monday, ParteDelDia.Noche, medicamento);

        Assert.Equal(2, pastillero.Casilleros.Count(c => c.Medicamentos.Contains(medicamento)));
    }

    [Fact]
    public void AgregarMedicamento_DiarioCadaXHorasEnDosMomentos_LanzaExcepcion()
    {
        // En el diario los casilleros valen para todos los días: dos momentos serían dos jornadas superpuestas.
        var pastillero = CrearPastillero(ModalidadPastillero.Diario, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = CrearMedicamentoCadaXHoras();
        pastillero.AgregarMedicamento(null, ParteDelDia.Manana, medicamento);

        Assert.Throws<DatoInvalidoException>(() =>
            pastillero.AgregarMedicamento(null, ParteDelDia.Noche, medicamento));
    }

    // --- Generar las tomas que faltan en un rango ---

    private static readonly DateOnly Martes = new(2026, 10, 6);
    private static readonly DateOnly Miercoles = new(2026, 10, 7);

    // Pastillero de mediodía (12:00) con la amoxicilina (cada 6 h, 4 veces) en las cajitas de lunes a miércoles.
    private static (Pastillero Pastillero, Medicamento Medicamento) CrearPastilleroDeTresDias()
    {
        var medicamento = CrearMedicamentoCadaXHoras();
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, ParteDelDia.Mediodia);
        pastillero.CambiarHora(ParteDelDia.Mediodia, new TimeOnly(12, 0));
        foreach (var dia in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday })
            pastillero.AgregarMedicamento(dia, ParteDelDia.Mediodia, medicamento);
        return (pastillero, medicamento);
    }

    [Fact]
    public void GenerarTomasFaltantes_SinExistentes_GeneraTodasLasDelRango()
    {
        var (pastillero, _) = CrearPastilleroDeTresDias();

        var nuevas = pastillero.GenerarTomasFaltantes(Lunes, Martes, Array.Empty<Toma>());

        Assert.Equal(8, nuevas.Count);
        Assert.Equal(4, nuevas.Count(t => t.Jornada == Martes));
    }

    [Fact]
    public void GenerarTomasFaltantes_ConLasTomasYaGuardadas_NoDevuelveNinguna()
    {
        var (pastillero, _) = CrearPastilleroDeTresDias();
        var guardadas = pastillero.GenerarTomas(Lunes);

        var nuevas = pastillero.GenerarTomasFaltantes(Lunes, Lunes, guardadas);

        Assert.Empty(nuevas);
    }

    [Fact]
    public void GenerarTomasFaltantes_SoloDevuelveLasQueFaltan()
    {
        var (pastillero, _) = CrearPastilleroDeTresDias();
        var guardadas = pastillero.GenerarTomas(Lunes).Take(2).ToList();

        var nuevas = pastillero.GenerarTomasFaltantes(Lunes, Lunes, guardadas);

        Assert.Equal(new[] { 3, 4 }, nuevas.Select(t => t.NumeroDeToma));
    }

    [Fact]
    public void GenerarTomasFaltantes_UltimaTomaGuardadaTardia_CorreLaJornadaSiguiente()
    {
        var (pastillero, _) = CrearPastilleroDeTresDias();
        var lunes = pastillero.GenerarTomas(Lunes);
        var ultima = lunes[3];
        var horaReal = ultima.FechaHoraProgramada.AddHours(2);
        ultima.RegistrarTomaTardia(horaReal, horaReal);

        var nuevas = pastillero.GenerarTomasFaltantes(Martes, Martes, lunes);

        Assert.Equal(horaReal.AddHours(6), nuevas[0].FechaHoraProgramada);
    }

    [Fact]
    public void GenerarTomasFaltantes_EncadenaElCorrimientoEntreLosDiasDelRango()
    {
        // Cada 6 h, 4 veces = 24 h: el atraso del lunes pasa al martes y del martes al miércoles.
        var (pastillero, _) = CrearPastilleroDeTresDias();
        var lunes = pastillero.GenerarTomas(Lunes);
        var horaReal = lunes[3].FechaHoraProgramada.AddHours(2);
        lunes[3].RegistrarTomaTardia(horaReal, horaReal);

        var nuevas = pastillero.GenerarTomasFaltantes(Martes, Miercoles, lunes);

        var primeraDelMiercoles = nuevas.Single(t => t.Jornada == Miercoles && t.NumeroDeToma == 1);
        Assert.Equal(horaReal.AddHours(30), primeraDelMiercoles.FechaHoraProgramada);
    }

    [Fact]
    public void GenerarTomasFaltantes_HastaAntesQueDesde_LanzaDatoInvalido()
    {
        var (pastillero, _) = CrearPastilleroDeTresDias();

        Assert.Throws<DatoInvalidoException>(() => pastillero.GenerarTomasFaltantes(Martes, Lunes, Array.Empty<Toma>()));
    }

    [Fact]
    public void GenerarTomasFaltantes_MasDeUnaSemana_LanzaDatoInvalido()
    {
        var (pastillero, _) = CrearPastilleroDeTresDias();

        Assert.Throws<DatoInvalidoException>(
            () => pastillero.GenerarTomasFaltantes(Lunes, Lunes.AddDays(Pastillero.MaximoDiasAGenerar), Array.Empty<Toma>()));
    }
}
