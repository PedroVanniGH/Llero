using System.ComponentModel.DataAnnotations;
using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record CambiarDisenoPastilleroDto(
    [EnumDataType(typeof(DisenoPastillero))] DisenoPastillero Diseno);
