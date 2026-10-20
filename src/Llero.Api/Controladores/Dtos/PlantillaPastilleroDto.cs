using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record PlantillaPastilleroDto(Guid Id, Guid PerfilId, string Nombre, DisenoPastillero Diseno,
    ModalidadPastillero Modalidad, IReadOnlyList<MomentoPlantilla> Momentos, IReadOnlyList<ColocacionPlantilla> Colocaciones)
{
    public static PlantillaPastilleroDto Desde(PlantillaPastillero plantilla) => new(
        plantilla.Id, plantilla.PerfilId, plantilla.Nombre, plantilla.Diseno, plantilla.Modalidad,
        plantilla.Momentos.ToArray(), plantilla.Colocaciones.ToArray());
}
