namespace Llero.Dominio.Entidades;

/// <summary>
/// Un momento del día del pastillero (mañana, mediodía, tarde o noche) con su hora configurada.
/// </summary>
public class Momento
{
    public Guid Id { get; private set; }
    public Guid PastilleroId { get; private set; }
    public MomentoDia Identificador { get; private set; }
    public TimeOnly HoraConfigurada { get; private set; }

    public Momento(MomentoDia identificador, TimeOnly horaConfigurada)
    {
        Id = Guid.NewGuid();
        Identificador = identificador;
        HoraConfigurada = horaConfigurada;
    }

    internal Momento(MomentoDia identificador, TimeOnly horaConfigurada, Guid pastilleroId)
        : this(identificador, horaConfigurada)
    {
        PastilleroId = pastilleroId;
    }

    /// <summary>
    /// Cambia la hora del momento. Es internal: solo la usa <see cref="Pastillero"/>,
    /// así la hora no se puede tocar desde fuera del dominio.
    /// </summary>
    internal void CambiarHora(TimeOnly nuevaHora)
    {
        HoraConfigurada = nuevaHora;
    }
}
