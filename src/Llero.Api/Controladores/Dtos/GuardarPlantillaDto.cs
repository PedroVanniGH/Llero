using System.ComponentModel.DataAnnotations;

namespace Llero.Api.Controladores.Dtos;

public record GuardarPlantillaDto([Required, MaxLength(100)] string Nombre, Guid PastilleroId);
