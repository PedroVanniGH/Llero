using Llero.App.Servicios;
using Llero.Dominio.Entidades;

namespace Llero.App.Tests.Servicios;

public class AutenticacionSimulada : IServicioAutenticacion
{
    public SesionUsuario? SesionActual { get; set; } = new(
        "token-de-prueba", DateTime.UtcNow.AddHours(1), "prueba@example.com", "Prueba");

    public void CerrarSesion() => SesionActual = null;
    public Task<SesionUsuario?> RecuperarSesionAsync() => Task.FromResult(SesionActual);
    public Task<SesionUsuario> IngresarAsync(string email, string contrasena) => throw new NotSupportedException();
    public Task<SesionUsuario> RegistrarAsync(string nombreCompleto, string email, string contrasena,
        IReadOnlyList<TipoVinculo>? rolesAdicionales = null) => throw new NotSupportedException();
}
