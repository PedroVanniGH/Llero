using Llero.App.Modelos;
using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

public class ServicioPlantillas(ClienteApi api, IActualizadorAlarmasPastilleros alarmas) : IServicioPlantillas
{
    public async Task<IReadOnlyList<PlantillaPastilleroInfo>> ListarAsync(Guid perfilId) =>
        await api.GetAsync<List<PlantillaPastilleroInfo>>($"api/perfiles/{perfilId}/plantillas");

    public Task<PlantillaPastilleroInfo> GuardarAsync(Guid perfilId, Guid pastilleroId, string nombre) =>
        api.PostAsync<PlantillaPastilleroInfo>($"api/perfiles/{perfilId}/plantillas", new { nombre, pastilleroId });

    public async Task<PastilleroInfo> AplicarAsync(Guid perfilId, Guid plantillaId, Guid pastilleroId)
    {
        var resultado = await api.PostAsync<PastilleroInfo>($"api/perfiles/{perfilId}/plantillas/{plantillaId}/aplicar", new { pastilleroId });
        await alarmas.ActualizarTratamientoAsync(perfilId);
        return resultado;
    }
}
