using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

public record DatosCreacionPastillero(
    string Nombre, DisenoPastillero Diseno, ModalidadPastillero Modalidad,
    IReadOnlyDictionary<ParteDelDia, TimeOnly> Horas,
    DatosDistribucionPersonalizada? DistribucionPersonalizada = null);
