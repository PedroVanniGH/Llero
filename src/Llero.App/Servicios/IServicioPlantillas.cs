using Llero.App.Modelos;

namespace Llero.App.Servicios;

public interface IServicioPlantillas
{
    Task<IReadOnlyList<PlantillaPastilleroInfo>> ListarAsync(Guid perfilId);
    Task<PlantillaPastilleroInfo> GuardarAsync(Guid perfilId, Guid pastilleroId, string nombre);
    Task<PastilleroInfo> AplicarAsync(Guid perfilId, Guid plantillaId, Guid pastilleroId);
}
