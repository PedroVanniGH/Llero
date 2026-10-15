namespace Llero.Dominio.Entidades;

/// <summary>
/// Un momento del día del pastillero (mañana, mediodía, tarde o noche) con su hora configurada.
/// </summary>
public class Momento
{
    public Guid Id { get; private set; }
    public Guid PastilleroId { get; private set; }
    public ParteDelDia Parte { get; private set; }
    public TimeOnly HoraConfigurada { get; private set; }

    public Momento(ParteDelDia parte, TimeOnly horaConfigurada)
    {
        Id = Guid.NewGuid();
        Parte = parte;
        HoraConfigurada = horaConfigurada;
    }

    internal Momento(ParteDelDia parte, TimeOnly horaConfigurada, Guid pastilleroId)
        : this(parte, horaConfigurada)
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
