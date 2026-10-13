using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class PastilleroTests
{
    // Se crean momentos nuevos en cada test para que ningún test dependa de lo que hizo otro.
    private static Momento Manana() => new(MomentoDia.Manana, new TimeOnly(8, 0));
    private static Momento Mediodia() => new(MomentoDia.Mediodia, new TimeOnly(13, 0));
    private static Momento Tarde() => new(MomentoDia.Tarde, new TimeOnly(18, 0));
    private static Momento Noche() => new(MomentoDia.Noche, new TimeOnly(21, 0));

    private static Pastillero CrearPastillero(ModalidadPastillero modalidad, params Momento[] momentos)
    {
        return new Pastillero("Mi pastillero", DisenoPastillero.RectangularIconos, modalidad, momentos);
    }

    private static Medicamento CrearMedicamento()
    {
        return new Medicamento(
            TipoMedicamento.Pastilla,
            "Ibuprofeno",
            "400 mg",
            "#FF8800",
            FormaMedicamento.Redonda,
            TipoHorario.HoraFija,
            intervaloHoras: null,
            new[] { DayOfWeek.Monday },
            new DateOnly(2026, 10, 1),
            fechaFin: null,
            stock: 10,
            umbralReposicion: 3,
            "Tomar con comida");
    }

    // Pastillero semanal de mañana y noche con un medicamento cargado en el primer casillero.
    private static Pastillero CrearPastilleroConMedicamento()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Noche());
        pastillero.Casilleros[0].AgregarMedicamento(CrearMedicamento());
        return pastillero;
    }

    [Fact]
    public void Constructor_AsignaIdentidadPersistenteAlPastilleroYSusMomentos()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Noche());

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
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Noche());

        Assert.Equal(14, pastillero.Casilleros.Count);
    }

    [Fact]
    public void Constructor_Diario_ArmaUnCasilleroPorMomento()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Diario, Manana(), Noche());

        Assert.Equal(2, pastillero.Casilleros.Count);
        Assert.All(pastillero.Casilleros, c => Assert.Null(c.Dia));
    }

    [Fact]
    public void Constructor_SinMomentos_LanzaExcepcion()
    {
        Assert.Throws<DatoInvalidoException>(() => CrearPastillero(ModalidadPastillero.Semanal));
    }

    [Fact]
    public void Constructor_MomentoRepetido_LanzaExcepcion()
    {
        var otraManana = new Momento(MomentoDia.Manana, new TimeOnly(9, 0));

        Assert.Throws<DatoInvalidoException>(
            () => CrearPastillero(ModalidadPastillero.Semanal, Manana(), otraManana));
    }

    [Fact]
    public void Constructor_GuardaElDiseno()
    {
        var pastillero = new Pastillero("Mi pastillero", DisenoPastillero.Tiras, ModalidadPastillero.Semanal, new[] { Manana() });

        Assert.Equal(DisenoPastillero.Tiras, pastillero.Diseno);
    }

    [Fact]
    public void Constructor_OrdenaLosMomentosDeLaMananaALaNoche()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Noche(), Manana(), Tarde());

        Assert.Equal(
            new[] { MomentoDia.Manana, MomentoDia.Tarde, MomentoDia.Noche },
            pastillero.Momentos.Select(m => m.Identificador));
    }

    [Fact]
    public void Constructor_CopiaLosMomentos_CambiarLaHoraNoAfectaAOtroPastillero()
    {
        var mananaCompartida = Manana();
        var pastillero1 = CrearPastillero(ModalidadPastillero.Semanal, mananaCompartida);
        var pastillero2 = CrearPastillero(ModalidadPastillero.Semanal, mananaCompartida);

        pastillero1.CambiarHora(MomentoDia.Manana, new TimeOnly(7, 30));

        Assert.Equal(new TimeOnly(8, 0), pastillero2.Momentos[0].HoraConfigurada);
        Assert.Equal(new TimeOnly(8, 0), mananaCompartida.HoraConfigurada);
    }

    [Fact]
    public void TieneMedicamentos_PastilleroVacio_DevuelveFalse()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana());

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
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Noche());

        pastillero.CambiarHora(MomentoDia.Manana, new TimeOnly(7, 30));

        var casillerosManana = pastillero.Casilleros.Where(c => c.Momento.Identificador == MomentoDia.Manana).ToList();
        Assert.Equal(7, casillerosManana.Count);
        Assert.All(casillerosManana, c => Assert.Equal(new TimeOnly(7, 30), c.Momento.HoraConfigurada));
    }

    [Fact]
    public void CambiarHora_ConMedicamentos_SePermite()
    {
        var pastillero = CrearPastilleroConMedicamento();

        pastillero.CambiarHora(MomentoDia.Noche, new TimeOnly(22, 0));

        Assert.Equal(new TimeOnly(22, 0), pastillero.Momentos.Single(m => m.Identificador == MomentoDia.Noche).HoraConfigurada);
    }

    [Fact]
    public void CambiarHora_MomentoQueNoEsta_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana());

        Assert.Throws<DatoInvalidoException>(() => pastillero.CambiarHora(MomentoDia.Noche, new TimeOnly(22, 0)));
    }

    [Fact]
    public void AgregarMomento_PastilleroVacio_RearmaCasillerosEnOrden()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Noche());

        pastillero.AgregarMomento(Mediodia());

        Assert.Equal(21, pastillero.Casilleros.Count);
        Assert.Equal(
            new[] { MomentoDia.Manana, MomentoDia.Mediodia, MomentoDia.Noche },
            pastillero.Momentos.Select(m => m.Identificador));
    }

    [Fact]
    public void AgregarMomento_Repetido_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana());

        Assert.Throws<DatoInvalidoException>(() => pastillero.AgregarMomento(Manana()));
    }

    [Fact]
    public void AgregarMomento_ConCuatroMomentos_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Mediodia(), Tarde(), Noche());

        // Ya están los 4 momentos posibles: agregar cualquiera es repetido o supera el máximo.
        Assert.Throws<DatoInvalidoException>(() => pastillero.AgregarMomento(Tarde()));
        Assert.Equal(4, pastillero.Momentos.Count);
    }

    [Fact]
    public void AgregarMomento_ConMedicamentos_LanzaExcepcionYNoCambiaNada()
    {
        var pastillero = CrearPastilleroConMedicamento();

        Assert.Throws<PastilleroConMedicamentosException>(() => pastillero.AgregarMomento(Mediodia()));
        Assert.Equal(2, pastillero.Momentos.Count);
        Assert.Equal(14, pastillero.Casilleros.Count);
        Assert.True(pastillero.TieneMedicamentos);
    }

    [Fact]
    public void QuitarMomento_PastilleroVacio_RearmaCasilleros()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Noche());

        pastillero.QuitarMomento(MomentoDia.Noche);

        Assert.Equal(7, pastillero.Casilleros.Count);
        Assert.All(pastillero.Casilleros, c => Assert.Equal(MomentoDia.Manana, c.Momento.Identificador));
    }

    [Fact]
    public void QuitarMomento_ElUnico_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana());

        Assert.Throws<DatoInvalidoException>(() => pastillero.QuitarMomento(MomentoDia.Manana));
    }

    [Fact]
    public void QuitarMomento_QueNoEsta_LanzaExcepcion()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Noche());

        Assert.Throws<DatoInvalidoException>(() => pastillero.QuitarMomento(MomentoDia.Tarde));
    }

    [Fact]
    public void QuitarMomento_ConMedicamentos_LanzaExcepcionYNoCambiaNada()
    {
        var pastillero = CrearPastilleroConMedicamento();

        Assert.Throws<PastilleroConMedicamentosException>(() => pastillero.QuitarMomento(MomentoDia.Noche));
        Assert.Equal(2, pastillero.Momentos.Count);
        Assert.Equal(14, pastillero.Casilleros.Count);
    }

    [Fact]
    public void CambiarModalidad_PastilleroVacio_RearmaCasilleros()
    {
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Noche());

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
        var pastillero = CrearPastillero(ModalidadPastillero.Semanal, Manana(), Noche());
        var medicamento = CrearMedicamento();
        pastillero.Casilleros[0].AgregarMedicamento(medicamento);

        pastillero.Casilleros[0].QuitarMedicamento(medicamento);
        pastillero.QuitarMomento(MomentoDia.Noche);

        Assert.Equal(7, pastillero.Casilleros.Count);
    }
}
