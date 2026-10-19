using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class TomaTests
{
    private static readonly DateTime HoraProgramada = new(2026, 10, 1, 8, 0, 0);
    private static readonly DateOnly Jornada = new(2026, 10, 1);

    private static Medicamento CrearMedicamento(int stock = 10, int umbral = 3)
    {
        return new Medicamento(
            Guid.NewGuid(),
            TipoMedicamento.Pastilla,
            "Ibuprofeno",
            "400 mg",
            "#FF8800",
            FormaMedicamento.Redonda,
            intervaloHoras: null,
            tomasPorJornada: null,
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
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        Assert.NotEqual(Guid.Empty, toma.Id);
        Assert.Equal(toma.Medicamento.Id, toma.MedicamentoId);
        Assert.Equal(EstadoToma.Pendiente, toma.Estado);
        Assert.Null(toma.FechaHoraRespuesta);
    }

    [Fact]
    public void Confirmar_TomadaDentroDelRango_CambiaEstadoYRegistraRespuesta()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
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
        var toma = new Toma(medicamento, HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        Assert.Throws<TomaFueraDeRangoException>(
            () => toma.Confirmar(EstadoToma.Tomada, HoraProgramada.AddMinutes(minutos)));

        Assert.Equal(EstadoToma.Pendiente, toma.Estado);
        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public void Confirmar_NoTomadaFueraDelRango_SePermite()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        toma.Confirmar(EstadoToma.NoTomada, HoraProgramada.AddHours(2));

        Assert.Equal(EstadoToma.NoTomada, toma.Estado);
    }

    [Fact]
    public void Confirmar_TransicionInvalida_LanzaExcepcion()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.Throws<TransicionDeEstadoInvalidaException>(
            () => toma.Confirmar(EstadoToma.NoTomada, HoraProgramada));
    }

    [Fact]
    public void Confirmar_Tomada_DescuentaUnaUnidadDeStock()
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.Equal(9, medicamento.Stock);
    }

    [Fact]
    public void Confirmar_NoTomada_NoDescuentaStock()
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        toma.Confirmar(EstadoToma.NoTomada, HoraProgramada);

        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public void Confirmar_StockQuedaEnUmbral_DevuelveAvisoDeReposicion()
    {
        var toma = new Toma(CrearMedicamento(stock: 4, umbral: 3), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        bool aviso = toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.True(aviso);
    }

    [Fact]
    public void Confirmar_StockQuedaPorEncimaDelUmbral_NoDevuelveAviso()
    {
        var toma = new Toma(CrearMedicamento(stock: 10, umbral: 3), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        bool aviso = toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.False(aviso);
    }

    [Fact]
    public void Confirmar_TomadaSinStock_LanzaExcepcionYNoCambiaEstado()
    {
        var toma = new Toma(CrearMedicamento(stock: 0, umbral: 0), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        Assert.Throws<StockInsuficienteException>(
            () => toma.Confirmar(EstadoToma.Tomada, HoraProgramada));

        Assert.Equal(EstadoToma.Pendiente, toma.Estado);
    }

    [Fact]
    public void Confirmar_PosponerDosVeces_PermiteYLaTerceraLanzaExcepcion()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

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
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.MarcarSinConfirmar();

        toma.Confirmar(correccion, HoraProgramada.AddMinutes(12));

        Assert.Equal(correccion, toma.Estado);
    }

    [Fact]
    public void Confirmar_TomadaTardiaDeSinConfirmarFueraDelRango_LanzaExcepcion()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.MarcarSinConfirmar();

        Assert.Throws<TomaFueraDeRangoException>(
            () => toma.Confirmar(EstadoToma.Tomada, HoraProgramada.AddMinutes(30)));

        Assert.Equal(EstadoToma.SinConfirmar, toma.Estado);
    }

    [Fact]
    public void MarcarSinConfirmar_Pendiente_CambiaEstadoSinRegistrarRespuesta()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        toma.MarcarSinConfirmar();

        Assert.Equal(EstadoToma.SinConfirmar, toma.Estado);
        Assert.Null(toma.FechaHoraRespuesta);
    }

    [Fact]
    public void MarcarSinConfirmar_Pospuesta_CambiaEstado()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.Pospuesta, HoraProgramada);

        toma.MarcarSinConfirmar();

        Assert.Equal(EstadoToma.SinConfirmar, toma.Estado);
    }

    [Fact]
    public void MarcarSinConfirmar_YaRespondida_LanzaExcepcionYNoCambiaEstado()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.Throws<TransicionDeEstadoInvalidaException>(() => toma.MarcarSinConfirmar());

        Assert.Equal(EstadoToma.Tomada, toma.Estado);
    }

    [Fact]
    public void Corregir_DeTomadaANoTomada_DevuelveUnaUnidadAlStock()
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        var ahora = HoraProgramada.AddHours(5);
        toma.Corregir(EstadoToma.NoTomada, ahora);

        Assert.Equal(EstadoToma.NoTomada, toma.Estado);
        Assert.Equal(ahora, toma.FechaHoraRespuesta);
        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public void Corregir_DeNoTomadaATomadaFueraDelRango_SePermiteYDescuentaStock()
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.NoTomada, HoraProgramada);

        toma.Corregir(EstadoToma.Tomada, HoraProgramada.AddHours(5));

        Assert.Equal(EstadoToma.Tomada, toma.Estado);
        Assert.Equal(9, medicamento.Stock);
    }

    [Fact]
    public void Corregir_DeSinConfirmarATomada_DescuentaStockYAvisaReposicion()
    {
        var medicamento = CrearMedicamento(stock: 4, umbral: 3);
        var toma = new Toma(medicamento, HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.MarcarSinConfirmar();

        bool aviso = toma.Corregir(EstadoToma.Tomada, HoraProgramada.AddHours(5));

        Assert.True(aviso);
        Assert.Equal(3, medicamento.Stock);
    }

    [Fact]
    public void Corregir_DeSinConfirmarANoTomada_NoTocaStock()
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.MarcarSinConfirmar();

        toma.Corregir(EstadoToma.NoTomada, HoraProgramada.AddHours(5));

        Assert.Equal(EstadoToma.NoTomada, toma.Estado);
        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public void Corregir_TomaPendiente_LanzaExcepcion()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        Assert.Throws<TransicionDeEstadoInvalidaException>(
            () => toma.Corregir(EstadoToma.Tomada, HoraProgramada));
    }

    [Fact]
    public void Corregir_ATomadaSinStock_LanzaExcepcionYNoCambiaEstado()
    {
        var toma = new Toma(CrearMedicamento(stock: 0, umbral: 0), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.NoTomada, HoraProgramada);

        Assert.Throws<StockInsuficienteException>(
            () => toma.Corregir(EstadoToma.Tomada, HoraProgramada.AddHours(1)));

        Assert.Equal(EstadoToma.NoTomada, toma.Estado);
    }

    // Cada 6 horas, 4 veces por jornada.
    private static Medicamento CrearMedicamentoCadaXHoras()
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
            fechaFin: null,
            stock: 20,
            umbralReposicion: 4,
            indicaciones: "");
    }

    [Fact]
    public void NuevaToma_GuardaJornadaParteDelDiaYNumero()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Noche, 1);

        Assert.Equal(Jornada, toma.Jornada);
        Assert.Equal(ParteDelDia.Noche, toma.ParteDelDia);
        Assert.Equal(1, toma.NumeroDeToma);
    }

    [Fact]
    public void NuevaToma_JornadaDistintaDelDiaQueSuena_SeRespeta()
    {
        // La toma 3 de una jornada que arranca el lunes a las 12 suena el martes a las 00:00.
        var martesALas0 = new DateTime(2026, 10, 6, 0, 0, 0);
        var lunes = new DateOnly(2026, 10, 5);

        var toma = new Toma(CrearMedicamentoCadaXHoras(), martesALas0, lunes, ParteDelDia.Mediodia, 3);

        Assert.Equal(lunes, toma.Jornada);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NuevaToma_NumeroMenorAUno_LanzaDatoInvalido(int numero)
    {
        Assert.Throws<DatoInvalidoException>(
            () => new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, numero));
    }

    [Fact]
    public void NuevaToma_HoraFijaConNumeroMayorAUno_LanzaDatoInvalido()
    {
        Assert.Throws<DatoInvalidoException>(
            () => new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 2));
    }

    [Fact]
    public void NuevaToma_CadaXHorasConNumeroIgualATomasPorJornada_SeCrea()
    {
        var toma = new Toma(CrearMedicamentoCadaXHoras(), HoraProgramada, Jornada, ParteDelDia.Mediodia, 4);

        Assert.Equal(4, toma.NumeroDeToma);
    }

    [Fact]
    public void NuevaToma_CadaXHorasConNumeroMayorATomasPorJornada_LanzaDatoInvalido()
    {
        Assert.Throws<DatoInvalidoException>(
            () => new Toma(CrearMedicamentoCadaXHoras(), HoraProgramada, Jornada, ParteDelDia.Mediodia, 5));
    }

    // --- Hora real ---

    [Fact]
    public void Confirmar_Tomada_GuardaLaHoraRealIgualALaRespuesta()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        var ahora = HoraProgramada.AddMinutes(10);

        toma.Confirmar(EstadoToma.Tomada, ahora);

        Assert.Equal(ahora, toma.FechaHoraReal);
    }

    [Fact]
    public void Confirmar_NoTomada_NoTieneHoraReal()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        toma.Confirmar(EstadoToma.NoTomada, HoraProgramada);

        Assert.Null(toma.FechaHoraReal);
    }

    [Fact]
    public void RegistrarTomaTardia_FueraDelRango_QuedaTomadaConLaHoraRealYDescuentaStock()
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        var horaReal = HoraProgramada.AddHours(2);
        var ahora = HoraProgramada.AddHours(3);

        toma.RegistrarTomaTardia(horaReal, ahora);

        Assert.Equal(EstadoToma.Tomada, toma.Estado);
        Assert.Equal(horaReal, toma.FechaHoraReal);
        Assert.Equal(ahora, toma.FechaHoraRespuesta);
        Assert.Equal(9, medicamento.Stock);
    }

    [Fact]
    public void RegistrarTomaTardia_SinConfirmar_LaCorrigeATomada()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.MarcarSinConfirmar();

        toma.RegistrarTomaTardia(HoraProgramada.AddHours(1), HoraProgramada.AddHours(5));

        Assert.Equal(EstadoToma.Tomada, toma.Estado);
    }

    [Fact]
    public void RegistrarTomaTardia_DevuelveTrueSiElStockLlegaAlUmbral()
    {
        var toma = new Toma(CrearMedicamento(stock: 4, umbral: 3), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        Assert.True(toma.RegistrarTomaTardia(HoraProgramada.AddHours(1), HoraProgramada.AddHours(1)));
    }

    [Fact]
    public void RegistrarTomaTardia_HoraRealEnElFuturo_LanzaDatoInvalidoYNoCambiaNada()
    {
        var medicamento = CrearMedicamento(stock: 10);
        var toma = new Toma(medicamento, HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        Assert.Throws<DatoInvalidoException>(
            () => toma.RegistrarTomaTardia(HoraProgramada.AddHours(2), HoraProgramada.AddHours(1)));
        Assert.Equal(EstadoToma.Pendiente, toma.Estado);
        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public void RegistrarTomaTardia_HoraRealAntesDeLaTolerancia_LanzaDatoInvalido()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        Assert.Throws<DatoInvalidoException>(
            () => toma.RegistrarTomaTardia(HoraProgramada.AddMinutes(-16), HoraProgramada));
    }

    [Fact]
    public void RegistrarTomaTardia_YaTomada_LanzaTransicionInvalida()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        Assert.Throws<TransicionDeEstadoInvalidaException>(
            () => toma.RegistrarTomaTardia(HoraProgramada.AddHours(1), HoraProgramada.AddHours(2)));
    }

    [Fact]
    public void Corregir_DeTomadaANoTomada_BorraLaHoraReal()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.Tomada, HoraProgramada);

        toma.Corregir(EstadoToma.NoTomada, HoraProgramada.AddHours(1));

        Assert.Null(toma.FechaHoraReal);
    }

    [Fact]
    public void HoraDeReferencia_SinHoraReal_EsLaProgramada()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.NoTomada, HoraProgramada);

        Assert.Equal(HoraProgramada, toma.HoraDeReferencia);
    }

    [Fact]
    public void HoraDeReferencia_ConHoraReal_EsLaReal()
    {
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);
        var horaReal = HoraProgramada.AddHours(2);
        toma.RegistrarTomaTardia(horaReal, horaReal);

        Assert.Equal(horaReal, toma.HoraDeReferencia);
    }

    // --- Reprogramar ---

    [Fact]
    public void Reprogramar_Pendiente_CambiaLaHoraProgramada()
    {
        var toma = new Toma(CrearMedicamentoCadaXHoras(), HoraProgramada, Jornada, ParteDelDia.Mediodia, 2);
        var nuevaHora = HoraProgramada.AddHours(1);

        toma.Reprogramar(nuevaHora);

        Assert.Equal(nuevaHora, toma.FechaHoraProgramada);
    }

    [Fact]
    public void Reprogramar_ConRespuesta_LanzaTomaYaRespondida()
    {
        var toma = new Toma(CrearMedicamentoCadaXHoras(), HoraProgramada, Jornada, ParteDelDia.Mediodia, 2);
        toma.Confirmar(EstadoToma.NoTomada, HoraProgramada);

        Assert.Throws<TomaYaRespondidaException>(() => toma.Reprogramar(HoraProgramada.AddHours(1)));
        Assert.Equal(HoraProgramada, toma.FechaHoraProgramada);
    }

    // --- EsUltimaDeLaJornada ---

    [Theory]
    [InlineData(1, false)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    public void EsUltimaDeLaJornada_CadaXHoras_SoloLaUltimaDeLaSerie(int numeroDeToma, bool esperado)
    {
        // El medicamento es cada 6 horas, 4 veces por jornada.
        var toma = new Toma(CrearMedicamentoCadaXHoras(), HoraProgramada, Jornada, ParteDelDia.Mediodia, numeroDeToma);

        Assert.Equal(esperado, toma.EsUltimaDeLaJornada);
    }

    [Fact]
    public void EsUltimaDeLaJornada_HoraFija_EsFalse()
    {
        // En hora fija no hay serie que reacomodar, aunque sea la única toma del casillero.
        var toma = new Toma(CrearMedicamento(), HoraProgramada, Jornada, ParteDelDia.Manana, 1);

        Assert.False(toma.EsUltimaDeLaJornada);
    }
}
