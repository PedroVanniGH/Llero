namespace Llero.Dominio.Entidades;

/// <summary>
/// Un momento del día del pastillero (mañana, mediodía, tarde o noche) con su hora configurada.
/// </summary>
public class Momento
{
    public MomentoDia Identificador { get; private set; }
    public TimeOnly HoraConfigurada { get; private set; }

    public Momento(MomentoDia identificador, TimeOnly horaConfigurada)
    {
        Identificador = identificador;
        HoraConfigurada = horaConfigurada;
    }
}
