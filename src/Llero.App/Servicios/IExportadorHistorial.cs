using Llero.App.Servicios.Dtos;

namespace Llero.App.Servicios;

/// <summary>
/// Escribe el historial en un archivo PDF. Es una interfaz porque la implementación usa las clases
/// de Android (<c>Platforms/Android/ExportadorHistorialPdf</c>) y el resto de la App no tiene que conocerlas.
/// </summary>
public interface IExportadorHistorial
{
    /// <summary>Crea el PDF en la ruta indicada (si ya existe, lo reemplaza).</summary>
    void Generar(string rutaArchivo, string nombrePerfil, DateOnly desde, DateOnly hasta, IReadOnlyList<TomaDto> tomas);
}
