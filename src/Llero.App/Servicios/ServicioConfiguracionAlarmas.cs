using System.Text.Json;
using Llero.App.Modelos;
using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

/// <summary>
/// Llama a api/cuenta/configuracion-alarmas y guarda la última versión en Preferences.
/// </summary>
public class ServicioConfiguracionAlarmas : IServicioConfiguracionAlarmas
{
    private const string Ruta = "api/cuenta/configuracion-alarmas";
    private const string ClaveCopia = "configuracion-alarmas";

    private readonly ClienteApi _api;
    private readonly IServicioAutenticacion _autenticacion;

    public ServicioConfiguracionAlarmas(ClienteApi api, IServicioAutenticacion autenticacion)
    {
        _api = api;
        _autenticacion = autenticacion;
    }

    public async Task<ConfiguracionAlarmaInfo> ObtenerAsync()
    {
        // Se usa al programar alarmas en segundo plano (por ejemplo, al reiniciar el celular): sin sesión
        // no se llama a la API, porque ClienteApi la daría por vencida y llevaría a la pantalla de ingreso.
        if (_autenticacion.SesionActual is not { EstaVencida: false })
            return LeerCopia() ?? ConfiguracionAlarmaInfo.DeFabrica;

        try
        {
            var configuracion = await _api.GetAsync<ConfiguracionAlarmaInfo>(Ruta);
            GuardarCopia(configuracion);
            return configuracion;
        }
        catch (ErrorDeApiException)
        {
            return LeerCopia() ?? ConfiguracionAlarmaInfo.DeFabrica;
        }
    }

    public async Task<ConfiguracionAlarmaInfo> CambiarAsync(ConfiguracionAlarmaInfo nueva)
    {
        var guardada = await _api.PutAsync<ConfiguracionAlarmaInfo>(Ruta, nueva);
        GuardarCopia(guardada);
        return guardada;
    }

    private static void GuardarCopia(ConfiguracionAlarmaInfo configuracion)
    {
        Preferences.Default.Set(ClaveCopia, JsonSerializer.Serialize(configuracion, ClienteApi.OpcionesJson));
    }

    private static ConfiguracionAlarmaInfo? LeerCopia()
    {
        var json = Preferences.Default.Get(ClaveCopia, string.Empty);
        if (json.Length == 0)
            return null;

        try
        {
            return JsonSerializer.Deserialize<ConfiguracionAlarmaInfo>(json, ClienteApi.OpcionesJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
