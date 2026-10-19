using Llero.Dominio.Entidades;

namespace Llero.App.Servicios.Api;

/// <summary>
/// La API rechazó un código de invitación porque la cuenta no tiene el rol que pide.
/// La pantalla puede ofrecer agregar <see cref="Rol"/> y volver a intentar.
/// </summary>
public class RolFaltanteException : ErrorDeApiException
{
    public TipoVinculo Rol { get; }

    public RolFaltanteException(string mensaje, TipoVinculo rol)
        : base(mensaje, 400)
    {
        Rol = rol;
    }
}
