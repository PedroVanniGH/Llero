using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Tests;

public class PerfilTests
{
    private const string Titular = "usuario-titular";
    private const string Cuidador = "usuario-cuidador";
    private const string OtroCuidador = "usuario-otro-cuidador";

    private static readonly DateTime Ahora = new(2026, 10, 1, 8, 0, 0);
    private static readonly IReadOnlyCollection<TipoVinculo> SoloCuidador = [TipoVinculo.Cuidador];
    private static readonly IReadOnlyCollection<TipoVinculo> Ambos = [TipoVinculo.Cuidador, TipoVinculo.Profesional];

    // Perfil con un cuidador ya vinculado, para los tests de desvincular.
    private static Perfil PerfilConCuidador()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");
        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora);
        perfil.AceptarInvitacion(codigo, Cuidador, SoloCuidador, Ahora);
        return perfil;
    }

    // ---------- Crear ----------

    [Fact]
    public void CrearPropio_ConDatosValidos_CreaPerfilPropio()
    {
        var perfil = Perfil.CrearPropio(Titular, "  Juan  ");

        Assert.NotEqual(Guid.Empty, perfil.Id);
        Assert.Equal("Juan", perfil.Nombre);
        Assert.Equal(Titular, perfil.TitularUsuarioId);
        Assert.False(perfil.EsACargo);
        Assert.Empty(perfil.Vinculos);
    }

    [Fact]
    public void CrearACargo_ConDatosValidos_CreaPerfilACargo()
    {
        var perfil = Perfil.CrearACargo(Titular, "Tomi");

        Assert.Equal("Tomi", perfil.Nombre);
        Assert.Equal(Titular, perfil.TitularUsuarioId);
        Assert.True(perfil.EsACargo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_SinNombre_LanzaExcepcion(string? nombre)
    {
        Assert.Throws<DatoInvalidoException>(() => Perfil.CrearPropio(Titular, nombre!));
        Assert.Throws<DatoInvalidoException>(() => Perfil.CrearACargo(Titular, nombre!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_SinTitular_LanzaExcepcion(string? titular)
    {
        Assert.Throws<DatoInvalidoException>(() => Perfil.CrearPropio(titular!, "Juan"));
    }

    // ---------- Cambiar nombre ----------

    [Fact]
    public void CambiarNombre_ConNombreValido_LoCambia()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");

        perfil.CambiarNombre(Titular, " Juan Pablo ");

        Assert.Equal("Juan Pablo", perfil.Nombre);
    }

    [Fact]
    public void CambiarNombre_Vacio_LanzaExcepcionYConservaElAnterior()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");

        Assert.Throws<DatoInvalidoException>(() => perfil.CambiarNombre(Titular, "  "));
        Assert.Equal("Juan", perfil.Nombre);
    }

    [Fact]
    public void CambiarNombre_PedidoPorOtraCuenta_LanzaExcepcionYConservaElNombre()
    {
        var perfil = PerfilConCuidador();

        Assert.Throws<AccionNoPermitidaException>(() => perfil.CambiarNombre(Cuidador, "Otro nombre"));
        Assert.Equal("Juan", perfil.Nombre);
    }

    // ---------- Generar código ----------

    [Fact]
    public void GenerarCodigo_QuedaAsociadoAlPerfilYConElTipoPedido()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");

        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Profesional, Ahora);

        Assert.Equal(perfil.Id, codigo.PerfilId);
        Assert.Equal(TipoVinculo.Profesional, codigo.Tipo);
        Assert.False(codigo.FueUsado);
    }

    [Fact]
    public void GenerarCodigo_PedidoPorUnVinculado_LanzaExcepcion()
    {
        // Un cuidador no puede invitar a otros al perfil que cuida.
        var perfil = PerfilConCuidador();

        Assert.Throws<AccionNoPermitidaException>(
            () => perfil.GenerarCodigo(Cuidador, TipoVinculo.Cuidador, Ahora));
    }

    // ---------- Aceptar invitación ----------

    [Fact]
    public void AceptarInvitacion_Valida_CreaElVinculoYUsaElCodigo()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");
        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora);
        var momentoDeAceptar = Ahora.AddHours(2);

        var vinculo = perfil.AceptarInvitacion(codigo, Cuidador, SoloCuidador, momentoDeAceptar);

        Assert.Single(perfil.Vinculos);
        Assert.Same(vinculo, perfil.Vinculos[0]);
        Assert.Equal(perfil.Id, vinculo.PerfilId);
        Assert.Equal(Cuidador, vinculo.UsuarioId);
        Assert.Equal(TipoVinculo.Cuidador, vinculo.Tipo);
        Assert.Equal(momentoDeAceptar, vinculo.FechaHoraCreacion);
        Assert.True(codigo.FueUsado);
    }

    [Fact]
    public void AceptarInvitacion_VariosCuidadores_SeVinculanTodos()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");

        perfil.AceptarInvitacion(perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora), Cuidador, SoloCuidador, Ahora);
        perfil.AceptarInvitacion(perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora), OtroCuidador, SoloCuidador, Ahora);

        Assert.Equal(2, perfil.Vinculos.Count);
    }

    [Fact]
    public void AceptarInvitacion_PerfilACargo_TambienSePuedeVincular()
    {
        var perfil = Perfil.CrearACargo(Titular, "Tomi");
        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora);

        perfil.AceptarInvitacion(codigo, Cuidador, SoloCuidador, Ahora);

        Assert.Single(perfil.Vinculos);
    }

    [Fact]
    public void AceptarInvitacion_CodigoDeOtroPerfil_LanzaExcepcionYNoUsaElCodigo()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");
        var otroPerfil = Perfil.CrearPropio("otro-titular", "María");
        var codigoDeOtro = otroPerfil.GenerarCodigo("otro-titular", TipoVinculo.Cuidador, Ahora);

        Assert.Throws<DatoInvalidoException>(
            () => perfil.AceptarInvitacion(codigoDeOtro, Cuidador, SoloCuidador, Ahora));

        Assert.Empty(perfil.Vinculos);
        Assert.False(codigoDeOtro.FueUsado);
    }

    [Fact]
    public void AceptarInvitacion_ElTitularASuPropioPerfil_LanzaExcepcion()
    {
        var perfil = Perfil.CrearACargo(Titular, "Tomi");
        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora);

        Assert.Throws<DatoInvalidoException>(
            () => perfil.AceptarInvitacion(codigo, Titular, SoloCuidador, Ahora));

        Assert.Empty(perfil.Vinculos);
        Assert.False(codigo.FueUsado);
    }

    [Fact]
    public void AceptarInvitacion_SinElRolQuePideElCodigo_LanzaExcepcionYNoUsaElCodigo()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");
        var codigoDeProfesional = perfil.GenerarCodigo(Titular, TipoVinculo.Profesional, Ahora);

        var excepcion = Assert.Throws<RolRequeridoException>(
            () => perfil.AceptarInvitacion(codigoDeProfesional, Cuidador, SoloCuidador, Ahora));

        Assert.Equal(TipoVinculo.Profesional, excepcion.RolRequerido);
        Assert.Empty(perfil.Vinculos);
        Assert.False(codigoDeProfesional.FueUsado);
    }

    [Fact]
    public void AceptarInvitacion_SinNingunRol_LanzaExcepcion()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");
        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora);

        Assert.Throws<RolRequeridoException>(
            () => perfil.AceptarInvitacion(codigo, Cuidador, [], Ahora));
    }

    [Fact]
    public void AceptarInvitacion_YaVinculado_LanzaExcepcionYNoUsaElSegundoCodigo()
    {
        var perfil = PerfilConCuidador();
        // Aunque el segundo código sea de otro tipo: una persona tiene un solo vínculo por perfil.
        var segundoCodigo = perfil.GenerarCodigo(Titular, TipoVinculo.Profesional, Ahora);

        Assert.Throws<VinculoDuplicadoException>(
            () => perfil.AceptarInvitacion(segundoCodigo, Cuidador, Ambos, Ahora));

        Assert.Single(perfil.Vinculos);
        Assert.False(segundoCodigo.FueUsado);
    }

    [Fact]
    public void AceptarInvitacion_CodigoVencido_LanzaExcepcionYNoVincula()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");
        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora);

        Assert.Throws<CodigoVencidoException>(
            () => perfil.AceptarInvitacion(codigo, Cuidador, SoloCuidador, Ahora.AddHours(25)));

        Assert.Empty(perfil.Vinculos);
    }

    [Fact]
    public void AceptarInvitacion_CodigoYaUsado_LanzaExcepcion()
    {
        var perfil = PerfilConCuidador();
        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora);
        perfil.AceptarInvitacion(codigo, OtroCuidador, SoloCuidador, Ahora);

        // Un tercero intenta reusar el mismo código.
        Assert.Throws<CodigoYaUsadoException>(
            () => perfil.AceptarInvitacion(codigo, "usuario-tercero", SoloCuidador, Ahora));
    }

    // ---------- Desvincular ----------

    [Fact]
    public void Desvincular_PedidoPorElTitular_QuitaElVinculo()
    {
        var perfil = PerfilConCuidador();

        perfil.Desvincular(solicitanteId: Titular, usuarioIdADesvincular: Cuidador);

        Assert.Empty(perfil.Vinculos);
    }

    [Fact]
    public void Desvincular_PedidoPorElPropioVinculado_QuitaElVinculo()
    {
        var perfil = PerfilConCuidador();

        perfil.Desvincular(solicitanteId: Cuidador, usuarioIdADesvincular: Cuidador);

        Assert.Empty(perfil.Vinculos);
    }

    [Fact]
    public void Desvincular_PedidoPorUnTercero_LanzaExcepcionYConservaElVinculo()
    {
        var perfil = PerfilConCuidador();

        Assert.Throws<AccionNoPermitidaException>(
            () => perfil.Desvincular(solicitanteId: OtroCuidador, usuarioIdADesvincular: Cuidador));

        Assert.Single(perfil.Vinculos);
    }

    [Fact]
    public void Desvincular_CuentaNoVinculada_LanzaExcepcion()
    {
        var perfil = PerfilConCuidador();

        Assert.Throws<DatoInvalidoException>(
            () => perfil.Desvincular(solicitanteId: Titular, usuarioIdADesvincular: OtroCuidador));
    }

    // ---------- Titular y borrado ----------

    [Fact]
    public void VerificarQueEsTitular_ConElTitular_NoLanza()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");

        perfil.VerificarQueEsTitular(Titular);
    }

    [Fact]
    public void VerificarQueEsTitular_ConOtraCuenta_LanzaExcepcion()
    {
        var perfil = PerfilConCuidador();

        Assert.Throws<AccionNoPermitidaException>(() => perfil.VerificarQueEsTitular(Cuidador));
    }

    [Fact]
    public void VerificarQueSePuedeBorrar_PerfilACargoPorSuTitular_NoLanza()
    {
        var perfil = Perfil.CrearACargo(Titular, "Tomi");

        perfil.VerificarQueSePuedeBorrar(Titular);
    }

    [Fact]
    public void VerificarQueSePuedeBorrar_PerfilPropio_LanzaExcepcion()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");

        Assert.Throws<DatoInvalidoException>(() => perfil.VerificarQueSePuedeBorrar(Titular));
    }

    [Fact]
    public void VerificarQueSePuedeBorrar_PedidoPorOtraCuenta_LanzaExcepcion()
    {
        var perfil = Perfil.CrearACargo(Titular, "Tomi");

        Assert.Throws<AccionNoPermitidaException>(() => perfil.VerificarQueSePuedeBorrar(Cuidador));
    }

    // ---------- Nivel de acceso ----------

    [Fact]
    public void AccesoDe_ElTitular_EsTotal()
    {
        var propio = Perfil.CrearPropio(Titular, "Juan");
        var aCargo = Perfil.CrearACargo(Titular, "Tomi");

        Assert.Equal(NivelDeAcceso.Total, propio.AccesoDe(Titular));
        Assert.Equal(NivelDeAcceso.Total, aCargo.AccesoDe(Titular));
    }

    [Fact]
    public void AccesoDe_UnCuidador_EsLectura()
    {
        var perfil = PerfilConCuidador();

        Assert.Equal(NivelDeAcceso.Lectura, perfil.AccesoDe(Cuidador));
    }

    [Fact]
    public void AccesoDe_UnProfesional_EsTratamientos()
    {
        var perfil = Perfil.CrearPropio(Titular, "Juan");
        var codigo = perfil.GenerarCodigo(Titular, TipoVinculo.Profesional, Ahora);
        perfil.AceptarInvitacion(codigo, "usuario-profesional", Ambos, Ahora);

        Assert.Equal(NivelDeAcceso.Tratamientos, perfil.AccesoDe("usuario-profesional"));
    }

    [Fact]
    public void AccesoDe_AlguienSinRelacion_EsNinguno()
    {
        var perfil = PerfilConCuidador();

        Assert.Equal(NivelDeAcceso.Ninguno, perfil.AccesoDe(OtroCuidador));
    }

    [Fact]
    public void AccesoDe_DespuesDeDesvincular_EsNinguno()
    {
        var perfil = PerfilConCuidador();
        perfil.Desvincular(Titular, Cuidador);

        Assert.Equal(NivelDeAcceso.Ninguno, perfil.AccesoDe(Cuidador));
    }

    [Fact]
    public void Desvincular_YDespuesVolverAVincular_EsPosible()
    {
        var perfil = PerfilConCuidador();
        perfil.Desvincular(Titular, Cuidador);

        var codigoNuevo = perfil.GenerarCodigo(Titular, TipoVinculo.Cuidador, Ahora);
        perfil.AceptarInvitacion(codigoNuevo, Cuidador, SoloCuidador, Ahora);

        Assert.Single(perfil.Vinculos);
    }
}
