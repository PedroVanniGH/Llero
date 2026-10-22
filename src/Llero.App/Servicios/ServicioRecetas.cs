using Llero.App.Modelos;
using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

/// <summary>Implementación de <see cref="IServicioRecetas"/>: cada método es una llamada a /api/perfiles/{id}/recetas.</summary>
public class ServicioRecetas : IServicioRecetas
{
    private readonly ClienteApi _api;
    private readonly IActualizadorAlarmasMedicamentos _alarmas;

    public ServicioRecetas(ClienteApi api, IActualizadorAlarmasMedicamentos alarmas)
    {
        _api = api;
        _alarmas = alarmas;
    }

    public Task<RecetaInfo> EmitirAsync(Guid perfilId, IReadOnlyList<DatosIndicacionReceta> indicaciones, string? observaciones)
    {
        return _api.PostAsync<RecetaInfo>(Ruta(perfilId), new { indicaciones, observaciones });
    }

    public async Task<IReadOnlyList<RecetaInfo>> ListarAsync(Guid perfilId)
    {
        return await _api.GetAsync<List<RecetaInfo>>(Ruta(perfilId));
    }

    public Task<RecetaInfo> ObtenerAsync(Guid perfilId, Guid recetaId)
    {
        return _api.GetAsync<RecetaInfo>($"{Ruta(perfilId)}/{recetaId}");
    }

    public Task<RevisionDeReceta> RevisarAsync(Guid perfilId, Guid recetaId)
    {
        return _api.GetAsync<RevisionDeReceta>($"{Ruta(perfilId)}/{recetaId}/revision");
    }

    public async Task<RecetaInfo> AplicarAsync(Guid perfilId, Guid recetaId)
    {
        var receta = await _api.PostAsync<RecetaInfo>($"{Ruta(perfilId)}/{recetaId}/aplicar");
        // Solo después de que la API aceptó: los medicamentos nuevos tienen que empezar a sonar.
        await _alarmas.ActualizarTratamientoAsync(perfilId);
        return receta;
    }

    public async Task AnularAsync(Guid perfilId, Guid recetaId)
    {
        await _api.DeleteAsync($"{Ruta(perfilId)}/{recetaId}");
        // Los medicamentos de la receta se dieron de baja: sus alarmas tienen que dejar de sonar.
        await _alarmas.ActualizarTratamientoAsync(perfilId);
    }

    private static string Ruta(Guid perfilId) => $"api/perfiles/{perfilId}/recetas";
}
