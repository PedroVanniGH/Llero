using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>
/// Pastilleros del usuario. Por ahora la única implementación es <see cref="ServicioPastilleroEjemplo"/>;
/// cuando el Tema 1 (Issue #7) publique los endpoints, se agrega la que llama a la API
/// y se cambia el registro en MauiProgram, sin tocar las pantallas.
/// </summary>
public interface IServicioPastillero
{
    /// <summary>
    /// true si los datos son de ejemplo y no del usuario. La pantalla lo avisa con un cartel
    /// para que nadie los confunda con un tratamiento real.
    /// </summary>
    bool UsaDatosDeEjemplo { get; }

    Task<IReadOnlyList<Pastillero>> ObtenerPastillerosAsync();
}
