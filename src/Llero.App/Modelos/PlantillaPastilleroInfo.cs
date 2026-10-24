using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

public record PlantillaPastilleroInfo(Guid Id, Guid PerfilId, string Nombre, DisenoPastillero Diseno,
    ModalidadPastillero Modalidad, IReadOnlyList<MomentoPlantilla> Momentos, IReadOnlyList<ColocacionPlantilla> Colocaciones,
    TipoDistribucionPastillero TipoDistribucion = TipoDistribucionPastillero.Generada,
    FormaPastillero Forma = FormaPastillero.Rectangular,
    int? FilasPersonalizadas = null,
    int? ColumnasPersonalizadas = null);
