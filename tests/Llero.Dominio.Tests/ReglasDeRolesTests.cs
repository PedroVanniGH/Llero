using Llero.Dominio.Entidades;
using Llero.Dominio.Excepciones;
using Llero.Dominio.Reglas;

namespace Llero.Dominio.Tests;

public class ReglasDeRolesTests
{
    private const string Ana = "usuario-ana";
    private static readonly DateTime Ahora = new(2026, 10, 1, 8, 0, 0);
    private static readonly IReadOnlyCollection<TipoVinculo> Ambos = [TipoVinculo.Cuidador, TipoVinculo.Profesional];

    // Crea un perfil de otro titular y vincula a la cuenta con el tipo indicado.
    private static Perfil PerfilVinculado(string nombre, string usuarioId, TipoVinculo tipo)
    {
        var perfil = Perfil.CrearPropio($"titular-de-{nombre}", nombre);
        var codigo = perfil.GenerarCodigo(perfil.TitularUsuarioId, tipo, Ahora);
        perfil.AceptarInvitacion(codigo, usuarioId, Ambos, Ahora);
        return perfil;
    }

    [Fact]
    public void QuitarRol_SinVinculos_NoPideConfirmacionNiCambiaNada()
    {
        var resultado = ReglasDeRoles.QuitarRol(TipoVinculo.Cuidador, Ana, [], confirmado: false);

        Assert.Empty(resultado);
    }

    [Fact]
    public void QuitarRol_ConVinculosSinConfirmar_LanzaExcepcionConLosNombresYNoDesvincula()
    {
        var juan = PerfilVinculado("Juan", Ana, TipoVinculo.Cuidador);
        var maria = PerfilVinculado("María", Ana, TipoVinculo.Cuidador);

        var excepcion = Assert.Throws<ConfirmacionRequeridaException>(
            () => ReglasDeRoles.QuitarRol(TipoVinculo.Cuidador, Ana, [juan, maria], confirmado: false));

        Assert.Equal(TipoVinculo.Cuidador, excepcion.Rol);
        Assert.Equal(["Juan", "María"], excepcion.PerfilesAfectados);
        Assert.Single(juan.Vinculos);
        Assert.Single(maria.Vinculos);
    }

    [Fact]
    public void QuitarRol_Confirmado_DesvinculaDeTodosYLosDevuelve()
    {
        var juan = PerfilVinculado("Juan", Ana, TipoVinculo.Cuidador);
        var maria = PerfilVinculado("María", Ana, TipoVinculo.Cuidador);

        var resultado = ReglasDeRoles.QuitarRol(TipoVinculo.Cuidador, Ana, [juan, maria], confirmado: true);

        Assert.Equal(2, resultado.Count);
        Assert.Empty(juan.Vinculos);
        Assert.Empty(maria.Vinculos);
    }

    [Fact]
    public void QuitarRol_SoloAfectaLosVinculosDeEseTipo()
    {
        var juan = PerfilVinculado("Juan", Ana, TipoVinculo.Cuidador);
        var pedro = PerfilVinculado("Pedro", Ana, TipoVinculo.Profesional);

        var resultado = ReglasDeRoles.QuitarRol(TipoVinculo.Cuidador, Ana, [juan, pedro], confirmado: true);

        Assert.Same(juan, Assert.Single(resultado));
        Assert.Empty(juan.Vinculos);
        Assert.Equal(NivelDeAcceso.Tratamientos, pedro.AccesoDe(Ana));
    }

    [Fact]
    public void QuitarRol_NoTocaLosVinculosDeOtrasPersonas()
    {
        var juan = PerfilVinculado("Juan", Ana, TipoVinculo.Cuidador);
        var codigo = juan.GenerarCodigo(juan.TitularUsuarioId, TipoVinculo.Cuidador, Ahora);
        juan.AceptarInvitacion(codigo, "usuario-otro-cuidador", Ambos, Ahora);

        ReglasDeRoles.QuitarRol(TipoVinculo.Cuidador, Ana, [juan], confirmado: true);

        Assert.Equal(NivelDeAcceso.Ninguno, juan.AccesoDe(Ana));
        Assert.Equal(NivelDeAcceso.Lectura, juan.AccesoDe("usuario-otro-cuidador"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void QuitarRol_SinCuenta_LanzaExcepcion(string? usuarioId)
    {
        Assert.Throws<DatoInvalidoException>(
            () => ReglasDeRoles.QuitarRol(TipoVinculo.Cuidador, usuarioId!, [], confirmado: true));
    }
}
