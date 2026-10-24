using Llero.App.Modelos;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>Cada operación devuelve el estado que la API guardó; no reconstruye entidades ni recalcula tomas.</summary>
public class ServicioPastilleros : IServicioPastilleros
{
    private readonly ClienteApi _api;
    private readonly IActualizadorAlarmasPastilleros _alarmas;

    public ServicioPastilleros(ClienteApi api, IActualizadorAlarmasPastilleros alarmas)
    {
        _api = api;
        _alarmas = alarmas;
    }

    public async Task BorrarAsync(Guid perfilId, Guid pastilleroId)
    {
        await _api.DeleteAsync($"{Ruta(perfilId)}/{pastilleroId}");
        await _alarmas.RetirarPastilleroAsync(perfilId);
    }

    public async Task<IReadOnlyList<PastilleroInfo>> ListarAsync(Guid perfilId) =>
        await _api.GetAsync<List<PastilleroInfo>>(Ruta(perfilId));

    public Task<PastilleroInfo> ObtenerAsync(Guid perfilId, Guid pastilleroId) =>
        _api.GetAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}");

    public Task<PastilleroInfo> CrearAsync(Guid perfilId, DatosCreacionPastillero datos) =>
        _api.PostAsync<PastilleroInfo>(Ruta(perfilId), datos);

    public Task<PastilleroInfo> CambiarDisenoAsync(Guid perfilId, Guid pastilleroId, DisenoPastillero diseno) =>
        _api.PutAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/diseno", new { diseno });

    public Task<PastilleroInfo> PersonalizarDistribucionAsync(
        Guid perfilId, Guid pastilleroId, DatosDistribucionPersonalizada distribucion) =>
        _api.PutAsync<PastilleroInfo>(
            $"{Ruta(perfilId)}/{pastilleroId}/distribucion/personalizada", distribucion);

    public Task<PastilleroInfo> UsarDistribucionGeneradaAsync(Guid perfilId, Guid pastilleroId) =>
        _api.DeleteAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/distribucion/personalizada");

    public Task<PastilleroInfo> CambiarModalidadAsync(Guid perfilId, Guid pastilleroId, ModalidadPastillero modalidad) =>
        ConAgendaAsync(_api.PutAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/modalidad", new { modalidad }), perfilId);

    public Task<PastilleroInfo> AgregarMomentoAsync(Guid perfilId, Guid pastilleroId, ParteDelDia parte, TimeOnly hora) =>
        ConAgendaAsync(_api.PostAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/momentos/{parte}", new { hora }), perfilId);

    public Task<PastilleroInfo> CambiarHoraAsync(Guid perfilId, Guid pastilleroId, ParteDelDia parte, TimeOnly hora) =>
        ConAgendaAsync(_api.PutAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/momentos/{parte}/hora", new { hora }), perfilId);

    public Task<PastilleroInfo> QuitarMomentoAsync(Guid perfilId, Guid pastilleroId, ParteDelDia parte) =>
        ConAgendaAsync(_api.DeleteAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/momentos/{parte}"), perfilId);

    public Task<PastilleroInfo> AgregarMedicamentoAsync(Guid perfilId, Guid pastilleroId, Guid casilleroId, Guid medicamentoId) =>
        ConAgendaAsync(_api.PostAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/casilleros/{casilleroId}/medicamentos/{medicamentoId}"), perfilId);

    public Task<PastilleroInfo> QuitarMedicamentoAsync(Guid perfilId, Guid pastilleroId, Guid casilleroId, Guid medicamentoId) =>
        ConAgendaAsync(_api.DeleteAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/casilleros/{casilleroId}/medicamentos/{medicamentoId}"), perfilId);

    private async Task<PastilleroInfo> ConAgendaAsync(Task<PastilleroInfo> pedido, Guid perfilId)
    {
        var resultado = await pedido;
        await _alarmas.ActualizarTratamientoAsync(perfilId);
        return resultado;
    }

    private static string Ruta(Guid perfilId) => $"api/perfiles/{perfilId}/pastilleros";
}
