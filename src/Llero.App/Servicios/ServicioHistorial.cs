using System.Globalization;
using Llero.App.Modelos;
using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

/// <summary>
/// Llama a los endpoints de historial y avisos de Llero.Api, y exporta el historial a PDF.
/// La última vez que se vieron los avisos se guarda en Preferences (ajustes simples del teléfono).
/// </summary>
public class ServicioHistorial : IServicioHistorial
{
    private const string ClaveAvisosVistos = "avisos-vistos-hasta";

    private readonly ClienteApi _api;
    private readonly IExportadorHistorial _exportador;

    public ServicioHistorial(ClienteApi api, IExportadorHistorial exportador)
    {
        _api = api;
        _exportador = exportador;
    }

    public async Task<IReadOnlyList<TomaInfo>> ListarAsync(Guid perfilId, DateOnly? desde = null, DateOnly? hasta = null)
    {
        return await _api.GetAsync<List<TomaInfo>>($"api/perfiles/{perfilId}/historial" + FiltroDeFechas.Armar(desde, hasta));
    }

    public async Task<IReadOnlyList<AvisoCuidadorInfo>> ObtenerAvisosAsync()
    {
        // Sin fecha guardada (primera vez), la API usa las últimas 24 horas.
        var vistosHasta = Preferences.Default.Get(ClaveAvisosVistos, string.Empty);
        var ruta = vistosHasta.Length == 0
            ? "api/avisos"
            : $"api/avisos?desde={Uri.EscapeDataString(vistosHasta)}";

        return await _api.GetAsync<List<AvisoCuidadorInfo>>(ruta);
    }

    public void MarcarAvisosComoVistos()
    {
        // Formato "o" (ISO 8601 con zona): la API lo lee como DateTimeOffset sin ambigüedad.
        Preferences.Default.Set(ClaveAvisosVistos, DateTimeOffset.Now.ToString("o", CultureInfo.InvariantCulture));
    }

    public async Task ExportarPdfAsync(string nombrePerfil, DateOnly desde, DateOnly hasta, IReadOnlyList<TomaInfo> tomas)
    {
        // La carpeta de caché es privada de la App; Android la limpia sola si necesita espacio.
        var nombreArchivo = $"historial-{desde:yyyy-MM-dd}-a-{hasta:yyyy-MM-dd}.pdf";
        var ruta = Path.Combine(FileSystem.CacheDirectory, nombreArchivo);

        _exportador.Generar(ruta, nombrePerfil, desde, hasta, tomas);

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = $"Historial de {nombrePerfil}",
            File = new ShareFile(ruta, "application/pdf")
        });
    }
}
