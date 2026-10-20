using Llero.App.Modelos;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>Cada operación devuelve el estado que la API guardó; no reconstruye entidades ni recalcula tomas.</summary>
public class ServicioPastilleros : IServicioPastilleros
{
    private readonly ClienteApi _api;

    public ServicioPastilleros(ClienteApi api) => _api = api;

    public async Task<IReadOnlyList<PastilleroInfo>> ListarAsync(Guid perfilId) =>
        await _api.GetAsync<List<PastilleroInfo>>(Ruta(perfilId));

    public Task<PastilleroInfo> ObtenerAsync(Guid perfilId, Guid pastilleroId) =>
        _api.GetAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}");

    public Task<PastilleroInfo> CrearAsync(Guid perfilId, DatosCreacionPastillero datos) =>
        _api.PostAsync<PastilleroInfo>(Ruta(perfilId), datos);

    public Task<PastilleroInfo> CambiarDisenoAsync(Guid perfilId, Guid pastilleroId, DisenoPastillero diseno) =>
        _api.PutAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/diseno", new { diseno });

    public Task<PastilleroInfo> CambiarModalidadAsync(Guid perfilId, Guid pastilleroId, ModalidadPastillero modalidad) =>
        _api.PutAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/modalidad", new { modalidad });

    public Task<PastilleroInfo> AgregarMomentoAsync(Guid perfilId, Guid pastilleroId, ParteDelDia parte, TimeOnly hora) =>
        _api.PostAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/momentos/{parte}", new { hora });

    public Task<PastilleroInfo> CambiarHoraAsync(Guid perfilId, Guid pastilleroId, ParteDelDia parte, TimeOnly hora) =>
        _api.PutAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/momentos/{parte}/hora", new { hora });

    public Task<PastilleroInfo> QuitarMomentoAsync(Guid perfilId, Guid pastilleroId, ParteDelDia parte) =>
        _api.DeleteAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/momentos/{parte}");

    public Task<PastilleroInfo> AgregarMedicamentoAsync(Guid perfilId, Guid pastilleroId, Guid casilleroId, Guid medicamentoId) =>
        _api.PostAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/casilleros/{casilleroId}/medicamentos/{medicamentoId}");

    public Task<PastilleroInfo> QuitarMedicamentoAsync(Guid perfilId, Guid pastilleroId, Guid casilleroId, Guid medicamentoId) =>
        _api.DeleteAsync<PastilleroInfo>($"{Ruta(perfilId)}/{pastilleroId}/casilleros/{casilleroId}/medicamentos/{medicamentoId}");

    private static string Ruta(Guid perfilId) => $"api/perfiles/{perfilId}/pastilleros";
}
