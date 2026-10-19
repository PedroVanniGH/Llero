using Llero.Dominio.Entidades;

namespace Llero.App.Servicios.Api;

/// <summary>
/// La API respondió 409: la acción haría perder vínculos y hay que confirmarla. Trae los nombres
/// de los perfiles afectados para que la pantalla arme el cartel ("Vas a dejar de estar vinculado a...").
/// </summary>
public class ConfirmacionNecesariaException : ErrorDeApiException
{
    public TipoVinculo Rol { get; }
    public IReadOnlyList<string> PerfilesAfectados { get; }

    public ConfirmacionNecesariaException(string mensaje, TipoVinculo rol, IReadOnlyList<string> perfilesAfectados)
        : base(mensaje, 409)
    {
        Rol = rol;
        PerfilesAfectados = perfilesAfectados;
    }
}
