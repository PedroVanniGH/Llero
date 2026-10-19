using Llero.Dominio.Entidades;

namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando una acción haría perder datos (por ejemplo, quitar un rol con perfiles vinculados)
/// y el usuario todavía no la confirmó. Trae los nombres de los perfiles afectados para que la App
/// le muestre al usuario exactamente qué va a perder antes de confirmar.
/// </summary>
public class ConfirmacionRequeridaException : DominioException
{
    public TipoVinculo Rol { get; }
    public IReadOnlyList<string> PerfilesAfectados { get; }

    public ConfirmacionRequeridaException(TipoVinculo rol, IReadOnlyList<string> perfilesAfectados)
        : base($"Si quitás el rol {rol} vas a dejar de estar vinculado a: {string.Join(", ", perfilesAfectados)}. Confirmá para continuar.")
    {
        Rol = rol;
        PerfilesAfectados = perfilesAfectados;
    }
}
