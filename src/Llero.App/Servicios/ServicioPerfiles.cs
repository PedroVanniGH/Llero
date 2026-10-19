using Llero.App.Modelos;
using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

/// <summary>Implementación de <see cref="IServicioPerfiles"/>: cada método es una llamada a /api/perfiles.</summary>
public class ServicioPerfiles : IServicioPerfiles
{
    private readonly ClienteApi _api;

    public ServicioPerfiles(ClienteApi api)
    {
        _api = api;
    }

    public async Task<IReadOnlyList<PerfilResumen>> ObtenerMisPerfilesAsync()
    {
        return await _api.GetAsync<List<PerfilResumen>>("api/perfiles");
    }

    public Task<PerfilResumen> CrearACargoAsync(string nombre)
    {
        return _api.PostAsync<PerfilResumen>("api/perfiles", new { nombre });
    }

    public Task<PerfilResumen> CambiarNombreAsync(Guid perfilId, string nombre)
    {
        return _api.PutAsync<PerfilResumen>($"api/perfiles/{perfilId}", new { nombre });
    }

    public Task BorrarAsync(Guid perfilId)
    {
        return _api.DeleteAsync($"api/perfiles/{perfilId}");
    }
}
