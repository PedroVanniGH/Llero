using System.Text.Json;
using Llero.App.Servicios.Dtos;

namespace Llero.App.Servicios;

/// <summary>
/// Llama a api/cuenta/configuracion-alarmas y guarda la última versión en Preferences.
/// </summary>
public class ServicioConfiguracionAlarmas : IServicioConfiguracionAlarmas
{
    private const string Ruta = "api/cuenta/configuracion-alarmas";
    private const string ClaveCopia = "configuracion-alarmas";

    private readonly ClienteApi _api;

    public ServicioConfiguracionAlarmas(ClienteApi api)
    {
        _api = api;
    }

    public async Task<ConfiguracionAlarmaDto> ObtenerAsync()
    {
        try
        {
            var configuracion = await _api.GetAsync<ConfiguracionAlarmaDto>(Ruta);
            GuardarCopia(configuracion);
            return configuracion;
        }
        catch (Exception ex) when (ex is SinConexionException or ErrorDeApiException)
        {
            return LeerCopia() ?? ConfiguracionAlarmaDto.DeFabrica;
        }
    }

    public async Task<ConfiguracionAlarmaDto> CambiarAsync(ConfiguracionAlarmaDto nueva)
    {
        var guardada = await _api.PutAsync<ConfiguracionAlarmaDto>(Ruta, nueva);
        GuardarCopia(guardada);
        return guardada;
    }

    private static void GuardarCopia(ConfiguracionAlarmaDto configuracion)
    {
        Preferences.Default.Set(ClaveCopia, JsonSerializer.Serialize(configuracion, ClienteApi.OpcionesJson));
    }

    private static ConfiguracionAlarmaDto? LeerCopia()
    {
        var json = Preferences.Default.Get(ClaveCopia, string.Empty);
        if (json.Length == 0)
            return null;

        try
        {
            return JsonSerializer.Deserialize<ConfiguracionAlarmaDto>(json, ClienteApi.OpcionesJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
