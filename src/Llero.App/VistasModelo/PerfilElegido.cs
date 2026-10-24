using Llero.App.Modelos;
using Llero.App.Servicios;

namespace Llero.App.VistasModelo;

/// <summary>
/// El perfil que se está mirando en la App (el que se elige en el Inicio). Lo comparten todas las pestañas:
/// Medicamentos, Pastilleros e Historial muestran los datos de este perfil. Es un estado de la pantalla, no
/// un dato de la API, por eso vive acá y no en Servicios. Se registra como singleton en MauiProgram.
/// </summary>
public class PerfilElegido
{
    private readonly IServicioPerfiles _perfiles;
    private List<PerfilResumen> _todos = new();

    /// <summary>El perfil que se muestra; null hasta que se cargan los perfiles.</summary>
    public PerfilResumen? Actual { get; private set; }

    /// <summary>Todos los perfiles de la cuenta: el propio, los a cargo y los vinculados.</summary>
    public IReadOnlyList<PerfilResumen> Todos => _todos;

    /// <summary>El selector solo se muestra si hay más de un perfil para elegir.</summary>
    public bool HayVarios => _todos.Count > 1;

    public PerfilElegido(IServicioPerfiles perfiles)
    {
        _perfiles = perfiles;
    }

    /// <summary>
    /// Trae "mis perfiles" de la API. Si el perfil elegido sigue en la lista, lo conserva (con los datos nuevos);
    /// si no (por ejemplo, lo desvincularon), vuelve al perfil propio.
    /// </summary>
    /// <exception cref="Servicios.Api.ErrorDeApiException">Sin conexión o si la API rechaza el pedido.</exception>
    public async Task ActualizarAsync()
    {
        _todos = (await _perfiles.ObtenerMisPerfilesAsync()).ToList();
        var anteriorId = Actual?.Id;

        Actual = _todos.FirstOrDefault(p => p.Id == anteriorId)
            ?? _todos.FirstOrDefault(p => p.EsPropio)
            ?? _todos.FirstOrDefault();
    }

    /// <summary>Lo mismo que <see cref="ActualizarAsync"/>, pero solo si todavía no se cargó (para las otras pestañas).</summary>
    public Task AsegurarAsync() => Actual is null ? ActualizarAsync() : Task.CompletedTask;

    public void Elegir(PerfilResumen perfil)
    {
        Actual = perfil;
    }

    /// <summary>Al cerrar sesión: la próxima cuenta que ingrese no tiene que ver los perfiles de esta.</summary>
    public void Olvidar()
    {
        _todos = new List<PerfilResumen>();
        Actual = null;
    }
}
