using System.Text.Json;
using Llero.App.Servicios.Api;

namespace Llero.App.Servicios;

/// <summary>
/// Un archivo JSON en la carpeta privada de la App que guarda un valor de tipo T. Es genérica para que
/// la cola de respuestas y las tomas descargadas usen el mismo código para leer y guardar.
/// Sobrevive si se cierra la App o se apaga el teléfono.
/// </summary>
/// <typeparam name="T">Lo que se guarda (por ejemplo, una lista de respuestas).</typeparam>
public class ArchivoJson<T> where T : class
{
    private readonly string _ruta;

    public ArchivoJson(string nombreArchivo)
    {
        _ruta = Path.Combine(FileSystem.AppDataDirectory, nombreArchivo);
    }

    /// <summary>Lo guardado, o null si no hay nada o el archivo está dañado.</summary>
    public async Task<T?> LeerAsync()
    {
        if (!File.Exists(_ruta))
            return null;

        try
        {
            await using var archivo = File.OpenRead(_ruta);
            return await JsonSerializer.DeserializeAsync<T>(archivo, ClienteApi.OpcionesJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Reemplaza lo guardado.</summary>
    public async Task GuardarAsync(T valor)
    {
        await using var archivo = File.Create(_ruta);
        await JsonSerializer.SerializeAsync(archivo, valor, ClienteApi.OpcionesJson);
    }

    /// <summary>Borra el archivo (si no existe, no hace nada).</summary>
    public void Borrar()
    {
        File.Delete(_ruta);
    }
}
