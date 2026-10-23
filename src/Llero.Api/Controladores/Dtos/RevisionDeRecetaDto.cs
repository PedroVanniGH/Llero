namespace Llero.Api.Controladores.Dtos;

/// <summary>
/// Los avisos que la App le muestra al paciente antes de aplicar. Si algo impide aplicarla,
/// la API no devuelve esto sino un 400 con el motivo.
/// </summary>
public record RevisionDeRecetaDto(IReadOnlyList<string> Advertencias);
