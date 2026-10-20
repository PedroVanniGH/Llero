using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>Los seis datos editables actualmente. El stock se carga mediante una operación separada.</summary>
public record DatosModificacionMedicamento(
    string Nombre, string Dosis, string Color, FormaMedicamento Forma,
    int UmbralReposicion, string? Indicaciones);
