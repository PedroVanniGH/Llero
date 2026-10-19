using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Relación entre una cuenta (cuidador o profesional) y el perfil de otra persona.
/// Solo lo crea <see cref="Perfil"/> al aceptar una invitación: por eso el constructor es internal.
/// </summary>
public class Vinculo
{
    public Guid Id { get; private set; }
    public Guid PerfilId { get; private set; }

    /// <summary>Id de la cuenta vinculada (el Id de Identity, que es un string).</summary>
    public string UsuarioId { get; private set; }

    public TipoVinculo Tipo { get; private set; }
    public DateTime FechaHoraCreacion { get; private set; }

    /// <exception cref="DatoInvalidoException">Si no se indica la cuenta que se vincula.</exception>
    internal Vinculo(Guid perfilId, string usuarioId, TipoVinculo tipo, DateTime fechaHoraCreacion)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            throw new DatoInvalidoException("El vínculo tiene que estar asociado a una cuenta.");

        Id = Guid.NewGuid();
        PerfilId = perfilId;
        UsuarioId = usuarioId;
        Tipo = tipo;
        FechaHoraCreacion = fechaHoraCreacion;
    }

    private Vinculo()
    {
        UsuarioId = null!;
    }
}
