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
    public void Modificar_DatosValidos_ActualizaYNormalizaSinCambiarIdentidadStockNiProgramacion()
    {
        var medicamento = Crear(intervaloHoras: 8, tomasPorJornada: 3,
            fechaFin: new DateOnly(2026, 12, 1));
        var id = medicamento.Id;
        var perfilId = medicamento.PerfilId;
        var dias = medicamento.DiasDeLaSemana.ToArray();
        var inicio = medicamento.FechaInicio;
        var fin = medicamento.FechaFin;

        medicamento.Modificar(" Nuevo nombre ", " 1 unidad ", "#aabbcc",
            FormaMedicamento.Ovalada, 5, " Nuevas indicaciones ");

        Assert.Equal("Nuevo nombre", medicamento.Nombre);
        Assert.Equal("1 unidad", medicamento.Dosis);
        Assert.Equal("#AABBCC", medicamento.Color);
        Assert.Equal(FormaMedicamento.Ovalada, medicamento.Forma);
        Assert.Equal(5, medicamento.UmbralReposicion);
        Assert.Equal("Nuevas indicaciones", medicamento.Indicaciones);
        Assert.Equal(id, medicamento.Id);
        Assert.Equal(perfilId, medicamento.PerfilId);
        Assert.Equal(TipoMedicamento.Pastilla, medicamento.Tipo);
        Assert.Equal(10, medicamento.Stock);
        Assert.Equal(8, medicamento.IntervaloHoras);
        Assert.Equal(3, medicamento.TomasPorJornada);
        Assert.Equal(dias, medicamento.DiasDeLaSemana);
        Assert.Equal(inicio, medicamento.FechaInicio);
        Assert.Equal(fin, medicamento.FechaFin);
    }

    [Fact]
    public void Modificar_SinIndicacionesYUmbralCero_AdmiteAmbosValores()
    {
        var medicamento = Crear();

        medicamento.Modificar("Nombre", "Dosis", "#AABBCC", FormaMedicamento.Redonda, 0, null);

        Assert.Equal(string.Empty, medicamento.Indicaciones);
        Assert.Equal(0, medicamento.UmbralReposicion);
    }

    [Theory]
    [MemberData(nameof(DatosEditablesInvalidos))]
    public void Modificar_DatoInvalido_NoCambiaNingunaPropiedad(
        string? nombre, string? dosis, string? color, FormaMedicamento forma, int umbral, string? indicaciones)
    {
        var medicamento = Crear();
        var anterior = EstadoDe(medicamento);

        Assert.Throws<DatoInvalidoException>(() =>
            medicamento.Modificar(nombre!, dosis!, color!, forma, umbral, indicaciones));

        Assert.Equal(anterior, EstadoDe(medicamento));
    }

    [Theory]
    [MemberData(nameof(DatosEditablesInvalidos))]
    public void Constructor_DatosEditablesInvalidos_AplicaLasMismasReglasQueModificar(
        string? nombre, string? dosis, string? color, FormaMedicamento forma, int umbral, string? indicaciones)
    {
        Assert.Throws<DatoInvalidoException>(() => new Medicamento(
            Guid.NewGuid(), TipoMedicamento.Pastilla, nombre!, dosis!, color!, forma,
            null, null, [DayOfWeek.Monday], new DateOnly(2026, 10, 1), null,
            10, umbral, indicaciones!));
    }

    public static IEnumerable<object?[]> DatosEditablesInvalidos()
    {
        yield return Caso(nombre: null);
        yield return Caso(nombre: "  ");
        yield return Caso(nombre: new string('a', 201));
        yield return Caso(dosis: null);
        yield return Caso(dosis: "  ");
        yield return Caso(dosis: new string('a', 101));
        yield return Caso(color: null);
        yield return Caso(color: "naranja");
        yield return Caso(color: "#AABBCC\n");
        yield return Caso(forma: (FormaMedicamento)99);
        yield return Caso(umbral: -1);
        yield return Caso(indicaciones: new string('a', 1001));
    }

    private static object?[] Caso(
        string? nombre = "Nombre", string? dosis = "Dosis", string? color = "#AABBCC",
        FormaMedicamento forma = FormaMedicamento.Redonda, int umbral = 3, string? indicaciones = "Indicaciones") =>
        [nombre, dosis, color, forma, umbral, indicaciones];

    private static object EstadoDe(Medicamento medicamento) => new
    {
        medicamento.Id, medicamento.PerfilId, medicamento.Tipo,
        medicamento.Nombre, medicamento.Dosis, medicamento.Color, medicamento.Forma,
        medicamento.Stock, medicamento.UmbralReposicion, medicamento.Indicaciones,
        medicamento.IntervaloHoras, medicamento.TomasPorJornada,
        medicamento.FechaInicio, medicamento.FechaFin,
        Dias = string.Join(",", medicamento.DiasDeLaSemana.OrderBy(dia => dia))
    };

    [Theory]
    [InlineData(0, 5, 5)]
    [InlineData(10, 5, 15)]
    [InlineData(int.MaxValue - 1, 1, int.MaxValue)]
    public void CargarStock_CantidadPositiva_SumaAlStockAnterior(int inicial, int cantidad, int esperado)
    {
        var medicamento = Crear(stock: inicial);

        medicamento.CargarStock(cantidad);

        Assert.Equal(esperado, medicamento.Stock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void CargarStock_CantidadNoPositiva_RechazaSinCambiarElMedicamento(int cantidad)
    {
        var medicamento = Crear();
        var anterior = EstadoDe(medicamento);

        Assert.Throws<DatoInvalidoException>(() => medicamento.CargarStock(cantidad));

        Assert.Equal(anterior, EstadoDe(medicamento));
    }

    [Theory]
    [InlineData(int.MaxValue, 1)]
    [InlineData(10, int.MaxValue)]
    public void CargarStock_SumaFueraDeRango_RechazaSinCambiarElMedicamento(int inicial, int cantidad)
    {
        var medicamento = Crear(stock: inicial);
        var anterior = EstadoDe(medicamento);

        Assert.Throws<DatoInvalidoException>(() => medicamento.CargarStock(cantidad));

        Assert.Equal(anterior, EstadoDe(medicamento));
    }

    [Fact]
    public void CargarStock_CargasConsecutivas_AcumulaLasUnidades()
    {
        var medicamento = Crear(stock: 10);

        medicamento.CargarStock(5);
        medicamento.CargarStock(3);

        Assert.Equal(18, medicamento.Stock);
    }

    [Fact]
    public void DarDeBaja_ConservaLosDatosYDejaDeEstarVigente()
    {
        var medicamento = Crear();
        var id = medicamento.Id;

        medicamento.DarDeBaja();
        medicamento.DarDeBaja();

        Assert.True(medicamento.EstaDeBaja);
        Assert.Equal(id, medicamento.Id);
        Assert.Equal("Ibuprofeno", medicamento.Nombre);
        Assert.Equal(10, medicamento.Stock);
        Assert.False(medicamento.EstaVigenteEl(new DateOnly(2026, 10, 5)));
    }

    [Fact]
    public void Modificar_MedicamentoDeBaja_RechazaLaEdicion()
    {
        var medicamento = Crear();
        medicamento.DarDeBaja();

        Assert.Throws<MedicamentoDeBajaException>(() => medicamento.Modificar(
            "Nuevo", "Dosis", "#AABBCC", FormaMedicamento.Redonda, 2, ""));

        Assert.Equal("Ibuprofeno", medicamento.Nombre);
    }

    [Fact]
    public void CargarStock_MedicamentoDeBaja_RechazaLaCarga()
    {
        var medicamento = Crear();
        medicamento.DarDeBaja();

        Assert.Throws<MedicamentoDeBajaException>(() => medicamento.CargarStock(5));

        Assert.Equal(10, medicamento.Stock);
    }

    [Fact]
    public void AgregarMedicamento_DeBaja_NoSePuedeVolverAColocar()
    {
        var medicamento = Crear();
        var pastillero = new Pastillero(medicamento.PerfilId, "Prueba", DisenoPastillero.Tiras,
            ModalidadPastillero.Diario, new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new(8, 0) });
        medicamento.DarDeBaja();

        Assert.Throws<MedicamentoDeBajaException>(() => pastillero.AgregarMedicamento(null, ParteDelDia.Manana, medicamento));

        Assert.Empty(Assert.Single(pastillero.Casilleros).Medicamentos);
    }

    [Fact]
    public void GenerarTomas_MedicamentoDadoDeBaja_NoGeneraAunqueSigaReferenciado()
    {
        var medicamento = Crear();
        var pastillero = new Pastillero(medicamento.PerfilId, "Prueba", DisenoPastillero.Tiras,
            ModalidadPastillero.Diario, new Dictionary<ParteDelDia, TimeOnly> { [ParteDelDia.Manana] = new(8, 0) });
        pastillero.AgregarMedicamento(null, ParteDelDia.Manana, medicamento);
        medicamento.DarDeBaja();

        Assert.Empty(pastillero.GenerarTomas(new DateOnly(2026, 10, 5)));
    }

    [Fact]
    public void CorregirHistorial_MedicamentoDeBaja_ConservaLaPosibilidadDeCorregirUnaRespuesta()
    {
        var medicamento = Crear();
        var ahora = new DateTime(2026, 10, 20, 12, 0, 0, DateTimeKind.Utc);
        var toma = new Toma(medicamento, ahora, new DateOnly(2026, 10, 20), ParteDelDia.Manana, 1);
        toma.Confirmar(EstadoToma.Tomada, ahora);
        medicamento.DarDeBaja();

        toma.Corregir(EstadoToma.NoTomada, ahora.AddHours(1));

        Assert.True(medicamento.EstaDeBaja);
        Assert.Equal(10, medicamento.Stock);
        Assert.Equal(EstadoToma.NoTomada, toma.Estado);
    }

    [Fact]
    public void ModificarProgramacion_ValidaYCambiaProgramacionSinTocarStock()
    {
        var medicamento = Crear();
        medicamento.ModificarProgramacion(8, 3, [DayOfWeek.Friday], new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 1));
        Assert.Equal(8, medicamento.IntervaloHoras);
        Assert.Equal(3, medicamento.TomasPorJornada);
        Assert.Equal(DayOfWeek.Friday, Assert.Single(medicamento.DiasDeLaSemana));
        Assert.Equal(new DateOnly(2026, 11, 1), medicamento.FechaInicio);
        Assert.Equal(10, medicamento.Stock);
    }

    [Theory]
    [InlineData(8, 4)]
    [InlineData(24, int.MaxValue)]
    [InlineData(0, 1)]
    public void ModificarProgramacion_Invalida_NoCambiaNada(int intervalo, int cantidad)
    {
        var medicamento = Crear();
        var antes = EstadoDe(medicamento);
        Assert.Throws<DatoInvalidoException>(() => medicamento.ModificarProgramacion(intervalo, cantidad,
            [DayOfWeek.Friday], new DateOnly(2026, 1, 1), null));
        Assert.Equal(antes, EstadoDe(medicamento));
    }

    [Fact]
    public void ModificarProgramacion_FinAnteriorAlInicio_Rechaza()
    {
        var medicamento = Crear();
        Assert.Throws<DatoInvalidoException>(() => medicamento.ModificarProgramacion(null, null,
            [DayOfWeek.Monday], new DateOnly(2026, 12, 1), new DateOnly(2026, 11, 1)));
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
