using Llero.Dominio.Entidades;

namespace Llero.Dominio.Excepciones;

/// <summary>
/// Se lanza cuando alguien intenta aceptar una invitación sin tener el rol que pide el código
/// (por ejemplo, un código de Cuidador en una cuenta que no tiene ese rol).
/// </summary>
public class RolRequeridoException : DominioException
{
    public TipoVinculo RolRequerido { get; }

    public RolRequeridoException(TipoVinculo rolRequerido)
        : base($"Para aceptar esta invitación necesitás el rol {rolRequerido}. Agregalo en tu cuenta y volvé a ingresar el código.")
    {
        RolRequerido = rolRequerido;
    }
}
