namespace Llero.App.Servicios;

/// <summary>
/// Inicio de sesión, registro y sesión guardada. Las pantallas dependen de esta interfaz
/// y no de la clase concreta, así se puede reemplazar sin tocarlas.
/// </summary>
public interface IServicioAutenticacion
{
    /// <summary>La sesión iniciada, o null si no hay nadie logueado.</summary>
    SesionUsuario? SesionActual { get; }

    /// <exception cref="AutenticacionException">Si los datos no son correctos o no hay conexión.</exception>
    Task<SesionUsuario> IngresarAsync(string email, string contrasena);

    /// <exception cref="AutenticacionException">Si los datos no son válidos o no hay conexión.</exception>
    Task<SesionUsuario> RegistrarAsync(string nombreCompleto, string email, string contrasena);

    /// <summary>Recupera la sesión guardada en el teléfono. Devuelve null si no hay o si venció.</summary>
    Task<SesionUsuario?> RecuperarSesionAsync();

    void CerrarSesion();
}
