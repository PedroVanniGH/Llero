namespace Llero.App.Servicios;

/// <summary>
/// Pide al usuario los permisos que necesitan las alarmas: mostrar notificaciones (Android 13 o más)
/// y programar alarmas exactas (Android 12). Si los rechaza, las alarmas igual se programan, pero
/// pueden no mostrarse o sonar con unos minutos de atraso.
/// </summary>
public interface IPermisosDeAlarmas
{
    /// <summary>Pide lo que falte. Tiene que llamarse con la App en pantalla.</summary>
    Task PedirAsync();
}
