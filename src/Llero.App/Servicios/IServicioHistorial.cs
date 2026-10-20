using Llero.App.Servicios.Dtos;

namespace Llero.App.Servicios;

/// <summary>
/// Historial de tomas de un perfil, los avisos al cuidador y la exportación a PDF.
/// </summary>
public interface IServicioHistorial
{
    /// <summary>Tomas que ya sonaron entre desde y hasta (sin fechas: la última semana), de la más nueva a la más vieja.</summary>
    /// <exception cref="SinConexionException">Si no hay conexión.</exception>
    /// <exception cref="ErrorDeApiException">Si la API rechaza el pedido (por ejemplo, más de 93 días).</exception>
    Task<IReadOnlyList<TomaDto>> ListarAsync(Guid perfilId, DateOnly? desde = null, DateOnly? hasta = null);

    /// <summary>
    /// Tomas No tomada o Sin confirmar de los perfiles que la cuenta cuida, desde la última vez que se marcaron
    /// como vistas. La pantalla las resalta al abrir la App y después llama a <see cref="MarcarAvisosComoVistos"/>.
    /// </summary>
    /// <exception cref="SinConexionException">Si no hay conexión.</exception>
    /// <exception cref="ErrorDeApiException">Si la API rechaza el pedido.</exception>
    Task<IReadOnlyList<AvisoCuidadorDto>> ObtenerAvisosAsync();

    /// <summary>Recuerda que los avisos hasta este momento ya se vieron.</summary>
    void MarcarAvisosComoVistos();

    /// <summary>Genera el PDF del historial y abre el menú de Android para compartirlo o guardarlo.</summary>
    /// <param name="nombrePerfil">De quién es el historial (va en el título).</param>
    /// <param name="tomas">Las tomas a incluir, normalmente las que devolvió <see cref="ListarAsync"/>.</param>
    Task ExportarPdfAsync(string nombrePerfil, DateOnly desde, DateOnly hasta, IReadOnlyList<TomaDto> tomas);
}
