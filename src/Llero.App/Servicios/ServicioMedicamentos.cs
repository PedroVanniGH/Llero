using Llero.App.Modelos;
using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

/// <summary>Conecta las operaciones de medicamentos con los endpoints mediante el cliente autenticado.</summary>
public class ServicioMedicamentos : IServicioMedicamentos
{
    private readonly ClienteApi _api;
    private readonly IActualizadorAlarmasMedicamentos _alarmas;

    public ServicioMedicamentos(ClienteApi api, IActualizadorAlarmasMedicamentos alarmas)
    {
        _api = api;
        _alarmas = alarmas;
    }

    public async Task<IReadOnlyList<MedicamentoInfo>> ListarAsync(Guid perfilId)
    {
        return await _api.GetAsync<List<MedicamentoInfo>>(Ruta(perfilId));
    }

    public Task<MedicamentoInfo> ObtenerAsync(Guid perfilId, Guid medicamentoId)
    {
        return _api.GetAsync<MedicamentoInfo>($"{Ruta(perfilId)}/{medicamentoId}");
    }

    public Task<MedicamentoInfo> CrearAsync(Guid perfilId, DatosCreacionMedicamento datos)
    {
        return _api.PostAsync<MedicamentoInfo>(Ruta(perfilId), datos);
    }

    public Task<MedicamentoInfo> ModificarAsync(Guid perfilId, Guid medicamentoId, DatosModificacionMedicamento datos)
    {
        return _api.PutAsync<MedicamentoInfo>($"{Ruta(perfilId)}/{medicamentoId}", datos);
    }

    public Task<MedicamentoInfo> CargarStockAsync(Guid perfilId, Guid medicamentoId, int cantidad)
    {
        return _api.PostAsync<MedicamentoInfo>($"{Ruta(perfilId)}/{medicamentoId}/stock", new { cantidad });
    }

    public async Task BorrarAsync(Guid perfilId, Guid medicamentoId)
    {
        await _api.DeleteAsync($"{Ruta(perfilId)}/{medicamentoId}");
        // Solo después de que la API aceptó la baja: no se depende de otra descarga de red.
        await _alarmas.RetirarMedicamentoAsync(perfilId, medicamentoId);
    }

    public async Task<MedicamentoInfo> ModificarProgramacionAsync(Guid perfilId, Guid medicamentoId, DatosProgramacionMedicamento datos)
    {
        var resultado = await _api.PutAsync<MedicamentoInfo>($"{Ruta(perfilId)}/{medicamentoId}/programacion", datos);
        await _alarmas.ActualizarTratamientoAsync(perfilId);
        return resultado;
    }

    private static string Ruta(Guid perfilId) => $"api/perfiles/{perfilId}/medicamentos";
}
