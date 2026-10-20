using Llero.App.Modelos;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>Implementación de <see cref="IServicioVinculos"/>: cada método es una llamada a la API.</summary>
public class ServicioVinculos : IServicioVinculos
{
    private readonly ClienteApi _api;

    public ServicioVinculos(ClienteApi api)
    {
        _api = api;
    }

    public Task<CodigoInvitacionInfo> GenerarCodigoAsync(Guid perfilId, TipoVinculo tipo)
    {
        return _api.PostAsync<CodigoInvitacionInfo>($"api/perfiles/{perfilId}/codigos", new { tipo });
    }

    public Task<PerfilResumen> AceptarInvitacionAsync(string codigo)
    {
        return _api.PostAsync<PerfilResumen>("api/vinculos/aceptar", new { codigo });
    }

    public async Task<IReadOnlyList<VinculoInfo>> ObtenerVinculosAsync(Guid perfilId)
    {
        return await _api.GetAsync<List<VinculoInfo>>($"api/perfiles/{perfilId}/vinculos");
    }

    public Task DesvincularAsync(Guid perfilId, string usuarioId)
    {
        // EscapeDataString: el Id va dentro de la ruta y no puede romperla.
        return _api.DeleteAsync($"api/perfiles/{perfilId}/vinculos/{Uri.EscapeDataString(usuarioId)}");
    }

    public async Task<IReadOnlyList<string>> ObtenerRolesAsync()
    {
        return await _api.GetAsync<List<string>>("api/cuenta/roles");
    }

    public async Task<IReadOnlyList<string>> AgregarRolAsync(TipoVinculo rol)
    {
        return await _api.PostAsync<List<string>>($"api/cuenta/roles/{rol}");
    }

    public async Task<IReadOnlyList<string>> QuitarRolAsync(TipoVinculo rol, bool confirmado)
    {
        // "true"/"false" en minúscula, como espera el parámetro de la API.
        return await _api.DeleteAsync<List<string>>($"api/cuenta/roles/{rol}?confirmar={(confirmado ? "true" : "false")}");
    }
}
