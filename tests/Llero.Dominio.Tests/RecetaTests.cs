using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class RecetaTests
{
    private const string Titular = "usuario-paciente";
    private const string Profesional = "usuario-medica";
    private const string Cuidador = "usuario-cuidador";

    // Lunes 5/10/2026: hoy en todos los tests.
    private static readonly DateOnly Hoy = new(2026, 10, 5);
    private static readonly DateTime Ahora = new(2026, 10, 5, 10, 0, 0, DateTimeKind.Utc);

    // Perfil con una profesional y un cuidador vinculados.
    private static Perfil PerfilConProfesional()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");
        perfil.AceptarInvitacion(perfil.GenerarCodigo(Titular, TipoVinculo.Profesional, Ahora), Profesional, [TipoVinculo.Profesional], Ahora);
        perfil.AceptarInvitacion(perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora), Cuidador, [TipoVinculo.Cuidador], Ahora);
        return perfil;
    }

    private static Pastillero CrearPastillero(Perfil perfil, ModalidadPastillero modalidad, params ParteDelDia[] partes)
    {
        var horas = partes.ToDictionary(parte => parte, parte => new TimeOnly(8 + (int)parte * 4, 0));
        return new Pastillero(perfil.Id, "Mi pastillero", DisenoPastillero.RectangularIconos, modalidad, horas);
    }

    // Ibuprofeno lunes, miércoles y viernes, a la mañana y a la noche.
    private static IndicacionDeReceta Ibuprofeno(DateOnly? inicio = null, DateOnly? fin = null, DayOfWeek[]? dias = null)
    {
        var desde = inicio ?? Hoy;
        return new IndicacionDeReceta(
            TipoMedicamento.Pastilla, "Ibuprofeno", "400 mg",
            [ParteDelDia.Manana, ParteDelDia.Noche], null, null,
            dias ?? [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday],
            desde, fin ?? desde.AddDays(30), "Con comida");
    }

    private static Receta Emitir(Perfil perfil, params IndicacionDeReceta[] indicaciones)
    {
        return Receta.Emitir(perfil, Profesional, indicaciones.Length > 0 ? indicaciones : [Ibuprofeno()], "Control en un mes", Ahora);
    }

    private static int PastillasEn(Pastillero pastillero, DayOfWeek? dia, ParteDelDia parte) =>
        pastillero.Casilleros.Single(c => c.Dia == dia && c.Momento.Parte == parte).Medicamentos.Count;

    // ---------- Emitir ----------

    [Fact]
    public void Emitir_PorUnProfesionalVinculado_CreaLaReceta()
    {
        var perfil = PerfilConProfesional();

        var receta = Emitir(perfil);

        Assert.Equal(perfil.Id, receta.PerfilId);
        Assert.Equal(Profesional, receta.ProfesionalUsuarioId);
        Assert.Single(receta.Indicaciones);
        Assert.False(receta.EstaAplicada);
        Assert.False(receta.EstaAnulada);
    }

    [Theory]
    [InlineData(Titular)]
    [InlineData(Cuidador)]
    [InlineData("usuario-sin-relacion")]
    public void Emitir_PorQuienNoEsProfesionalDelPerfil_LanzaExcepcion(string usuario)
    {
        var perfil = PerfilConProfesional();

        Assert.Throws<AccionNoPermitidaException>(
            () => Receta.Emitir(perfil, usuario, [Ibuprofeno()], null, Ahora));
    }

    [Fact]
    public void Emitir_SinIndicaciones_LanzaExcepcion()
    {
        var perfil = PerfilConProfesional();

        Assert.Throws<DatoInvalidoException>(() => Receta.Emitir(perfil, Profesional, [], null, Ahora));
    }

    // ---------- Revisar ----------

    [Fact]
    public void Revisar_Valida_AvisaCargarStockYRevisarColor()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        var avisos = Emitir(perfil).Revisar(pastillero, [], Hoy);

        Assert.Contains(avisos, aviso => aviso.StartsWith("Cargá el stock"));
        Assert.Contains(avisos, aviso => aviso.StartsWith("Revisá el color"));
    }

    [Fact]
    public void Revisar_ConMedicamentoDelMismoNombre_AvisaPosibleRepetido()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var existente = new Medicamento(perfil.Id, TipoMedicamento.Pastilla, "ibuprofeno", "200 mg", "#FF8800",
            FormaMedicamento.Redonda, null, null, [DayOfWeek.Monday], Hoy, null, 10, 2, "");

        var avisos = Emitir(perfil).Revisar(pastillero, [existente], Hoy);

        Assert.Contains(avisos, aviso => aviso.StartsWith("Ya tenés un medicamento llamado Ibuprofeno"));
    }

    [Fact]
    public void Revisar_QueEmpiezaMasAdelante_LoAvisa()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);

        var avisos = Emitir(perfil, Ibuprofeno(inicio: Hoy.AddDays(10))).Revisar(pastillero, [], Hoy);

        Assert.Contains(avisos, aviso => aviso.Contains("empieza el 15/10"));
    }

    [Fact]
    public void Revisar_CajitaMuyLlena_LoAvisa()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var indicaciones = Enumerable.Range(1, Receta.PastillasPorCajitaParaAvisar + 1)
            .Select(i => new IndicacionDeReceta(TipoMedicamento.Pastilla, $"Remedio {i}", "1 unidad",
                [ParteDelDia.Manana], null, null, [DayOfWeek.Monday], Hoy, null, null))
            .ToArray();

        var avisos = Emitir(perfil, indicaciones).Revisar(pastillero, [], Hoy);

        Assert.Contains(avisos, aviso => aviso.StartsWith("La cajita del lunes a la mañana va a tener 6 pastillas"));
    }

    [Fact]
    public void Revisar_SinPastillero_LanzaExcepcion()
    {
        var perfil = PerfilConProfesional();

        var excepcion = Assert.Throws<DatoInvalidoException>(() => Emitir(perfil).Revisar(null, [], Hoy));

        Assert.Contains("no tenés un pastillero", excepcion.Message);
    }

    [Fact]
    public void Revisar_FaltaUnMomentoQuePideLaReceta_LanzaExcepcionConElNombre()
    {
        var perfil = PerfilConProfesional();
        var soloManana = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana);

        var excepcion = Assert.Throws<DatoInvalidoException>(() => Emitir(perfil).Revisar(soloManana, [], Hoy));

        Assert.Contains("la noche", excepcion.Message);
    }

    [Fact]
    public void Revisar_PastilleroDiarioConDiasEspecificos_LanzaExcepcion()
    {
        var perfil = PerfilConProfesional();
        var diario = CrearPastillero(perfil, ModalidadPastillero.Diario, ParteDelDia.Manana, ParteDelDia.Noche);

        Assert.Throws<DatoInvalidoException>(() => Emitir(perfil).Revisar(diario, [], Hoy));
    }

    [Fact]
    public void Revisar_PastilleroDiarioConTodosLosDias_EsValida()
    {
        var perfil = PerfilConProfesional();
        var diario = CrearPastillero(perfil, ModalidadPastillero.Diario, ParteDelDia.Manana, ParteDelDia.Noche);

        var avisos = Emitir(perfil, Ibuprofeno(dias: Enum.GetValues<DayOfWeek>())).Revisar(diario, [], Hoy);

        Assert.NotEmpty(avisos);
    }

    [Fact]
    public void Revisar_RecetaQueYaTermino_LanzaExcepcion()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var vieja = Ibuprofeno(inicio: Hoy.AddDays(-40), fin: Hoy.AddDays(-10));

        Assert.Throws<DatoInvalidoException>(() => Emitir(perfil, vieja).Revisar(pastillero, [], Hoy));
    }

    // ---------- Aplicar ----------

    [Fact]
    public void Aplicar_CreaLosMedicamentosConDosisBloqueadaYLosUbicaEnSusCajitas()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var receta = Emitir(perfil);

        var creado = Assert.Single(receta.Aplicar(perfil, Titular, pastillero, Hoy, Ahora));

        Assert.Equal(receta.Id, creado.RecetaId);
        Assert.True(creado.FueIndicadoPorProfesional);
        Assert.Equal("400 mg", creado.Dosis);
        Assert.Equal(0, creado.Stock);
        Assert.Equal(Receta.ColorPorDefecto, creado.Color);
        Assert.True(receta.EstaAplicada);

        // Lunes, miércoles y viernes, mañana y noche; el martes no.
        Assert.Equal(1, PastillasEn(pastillero, DayOfWeek.Monday, ParteDelDia.Manana));
        Assert.Equal(1, PastillasEn(pastillero, DayOfWeek.Friday, ParteDelDia.Noche));
        Assert.Equal(0, PastillasEn(pastillero, DayOfWeek.Tuesday, ParteDelDia.Manana));
    }

    [Fact]
    public void Aplicar_ElPastilleroGeneraLasTomasSegunLaReceta()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        Emitir(perfil).Aplicar(perfil, Titular, pastillero, Hoy, Ahora);

        Assert.Equal(2, pastillero.GenerarTomas(Hoy).Count);           // lunes: mañana y noche
        Assert.Empty(pastillero.GenerarTomas(Hoy.AddDays(1)));         // martes: nada
    }

    [Fact]
    public void Aplicar_EnPastilleroDiario_UbicaEnLasCajitasDeTodosLosDias()
    {
        var perfil = PerfilConProfesional();
        var diario = CrearPastillero(perfil, ModalidadPastillero.Diario, ParteDelDia.Manana, ParteDelDia.Noche);

        Emitir(perfil, Ibuprofeno(dias: Enum.GetValues<DayOfWeek>())).Aplicar(perfil, Titular, diario, Hoy, Ahora);

        Assert.Equal(1, PastillasEn(diario, null, ParteDelDia.Manana));
        Assert.Equal(1, PastillasEn(diario, null, ParteDelDia.Noche));
    }

    [Theory]
    [InlineData(Profesional)]
    [InlineData(Cuidador)]
    public void Aplicar_PorQuienNoEsElTitular_LanzaExcepcion(string usuario)
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var receta = Emitir(perfil);

        Assert.Throws<AccionNoPermitidaException>(() => receta.Aplicar(perfil, usuario, pastillero, Hoy, Ahora));
        Assert.False(receta.EstaAplicada);
    }

    [Fact]
    public void Aplicar_DosVeces_LanzaExcepcion()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var receta = Emitir(perfil);
        receta.Aplicar(perfil, Titular, pastillero, Hoy, Ahora);

        var excepcion = Assert.Throws<DatoInvalidoException>(() => receta.Aplicar(perfil, Titular, pastillero, Hoy, Ahora));
        Assert.Contains("cargá stock", excepcion.Message);
    }

    [Fact]
    public void Aplicar_ConUnBloqueo_NoUbicaNadaNiQuedaAplicada()
    {
        var perfil = PerfilConProfesional();
        var soloManana = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana);
        var receta = Emitir(perfil);

        Assert.Throws<DatoInvalidoException>(() => receta.Aplicar(perfil, Titular, soloManana, Hoy, Ahora));

        Assert.False(receta.EstaAplicada);
        Assert.False(soloManana.TieneMedicamentos);
    }

    // ---------- Anular ----------

    [Fact]
    public void Anular_PorQuienLaEmitio_DaDeBajaSusMedicamentosYQuedaEnElHistorial()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var receta = Emitir(perfil);
        var creados = receta.Aplicar(perfil, Titular, pastillero, Hoy, Ahora);

        var dadosDeBaja = receta.Anular(perfil, Profesional, creados, pastillero, Ahora.AddDays(1));

        Assert.True(receta.EstaAnulada);
        Assert.Single(receta.Indicaciones);                     // la receta se conserva
        Assert.True(Assert.Single(dadosDeBaja).EstaDeBaja);
        Assert.Empty(pastillero.GenerarTomas(Hoy.AddDays(2)));  // miércoles: ya no suena
    }

    [Fact]
    public void Anular_SacaLosMedicamentosDeLasCajitasYElPastilleroSePuedeVolverAModificar()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var receta = Emitir(perfil);
        var creados = receta.Aplicar(perfil, Titular, pastillero, Hoy, Ahora);

        receta.Anular(perfil, Profesional, creados, pastillero, Ahora);

        Assert.False(pastillero.TieneMedicamentos);
        // Con el pastillero vacío se puede cambiar su forma (antes de este arreglo quedaba bloqueado).
        pastillero.CambiarModalidad(ModalidadPastillero.Diario);
    }

    [Fact]
    public void Anular_SinAplicar_NoDaDeBajaNada()
    {
        var perfil = PerfilConProfesional();
        var receta = Emitir(perfil);

        Assert.Empty(receta.Anular(perfil, Profesional, [], null, Ahora));
        Assert.True(receta.EstaAnulada);
    }

    [Theory]
    [InlineData(Cuidador)]
    [InlineData("usuario-otra-profesional")]
    public void Anular_NiQuienLaEmitioNiElTitular_LanzaExcepcion(string usuario)
    {
        var perfil = PerfilConProfesional();
        var receta = Emitir(perfil);

        Assert.Throws<AccionNoPermitidaException>(() => receta.Anular(perfil, usuario, [], null, Ahora));
        Assert.False(receta.EstaAnulada);
    }

    [Fact]
    public void Anular_PorElProfesional_NoQuedaComoDejadaPorElPaciente()
    {
        var perfil = PerfilConProfesional();
        var receta = Emitir(perfil);

        receta.Anular(perfil, Profesional, [], null, Ahora);

        Assert.False(receta.LaDejoElPaciente);
    }

    [Fact]
    public void Anular_PorElTitularDesvinculadoDelProfesional_DaDeBajaSusMedicamentosYQuedaComoDejada()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var receta = Emitir(perfil);
        var creados = receta.Aplicar(perfil, Titular, pastillero, Hoy, Ahora);
        perfil.Desvincular(Titular, Profesional);

        var dadosDeBaja = receta.Anular(perfil, Titular, creados, pastillero, Ahora);

        Assert.True(receta.EstaAnulada);
        Assert.True(receta.LaDejoElPaciente);
        Assert.True(Assert.Single(dadosDeBaja).EstaDeBaja);
        Assert.False(pastillero.TieneMedicamentos);
    }

    [Fact]
    public void Anular_ConElPerfilDeOtraPersona_LanzaExcepcion()
    {
        var receta = Emitir(PerfilConProfesional());
        var otro = Perfil.CrearPropio(Titular, "Otra persona");

        Assert.Throws<DatoInvalidoException>(() => receta.Anular(otro, Titular, [], null, Ahora));
    }

    [Fact]
    public void Anular_DosVeces_LanzaExcepcion()
    {
        var perfil = PerfilConProfesional();
        var receta = Emitir(perfil);
        receta.Anular(perfil, Profesional, [], null, Ahora);

        Assert.Throws<DatoInvalidoException>(() => receta.Anular(perfil, Profesional, [], null, Ahora));
    }

    [Fact]
    public void Anular_NoTocaMedicamentosDeOtraReceta()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var primera = Emitir(perfil);
        var deLaPrimera = primera.Aplicar(perfil, Titular, pastillero, Hoy, Ahora);
        var segunda = Emitir(perfil);

        segunda.Anular(perfil, Profesional, deLaPrimera, pastillero, Ahora);

        Assert.False(deLaPrimera[0].EstaDeBaja);
    }

    [Fact]
    public void Aplicar_UnaRecetaAnulada_LanzaExcepcion()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var receta = Emitir(perfil);
        receta.Anular(perfil, Profesional, [], null, Ahora);

        Assert.Throws<DatoInvalidoException>(() => receta.Aplicar(perfil, Titular, pastillero, Hoy, Ahora));
    }

    // ---------- El medicamento indicado ----------

    [Fact]
    public void MedicamentoIndicado_NoDejaCambiarLaDosis()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = Emitir(perfil).Aplicar(perfil, Titular, pastillero, Hoy, Ahora)[0];

        Assert.Throws<AccionNoPermitidaException>(
            () => medicamento.Modificar("Ibuprofeno", "800 mg", "#FF8800", FormaMedicamento.Ovalada, 5, "Con comida"));
        Assert.Equal("400 mg", medicamento.Dosis);
    }

    [Fact]
    public void MedicamentoIndicado_DejaCambiarColorFormaYUmbral()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = Emitir(perfil).Aplicar(perfil, Titular, pastillero, Hoy, Ahora)[0];

        medicamento.Modificar("Ibuprofeno", "400 mg", "#FF8800", FormaMedicamento.Ovalada, 5, "Con comida");
        medicamento.CargarStock(30);

        Assert.Equal("#FF8800", medicamento.Color);
        Assert.Equal(FormaMedicamento.Ovalada, medicamento.Forma);
        Assert.Equal(30, medicamento.Stock);
    }

    [Fact]
    public void MedicamentoIndicado_NoDejaCambiarElHorario()
    {
        var perfil = PerfilConProfesional();
        var pastillero = CrearPastillero(perfil, ModalidadPastillero.Semanal, ParteDelDia.Manana, ParteDelDia.Noche);
        var medicamento = Emitir(perfil).Aplicar(perfil, Titular, pastillero, Hoy, Ahora)[0];

        Assert.Throws<AccionNoPermitidaException>(
            () => medicamento.ModificarProgramacion(null, null, [DayOfWeek.Tuesday], Hoy, null));
    }
}
