using System.ComponentModel.DataAnnotations;
using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record CambiarModalidadPastilleroDto(
    [EnumDataType(typeof(ModalidadPastillero))] ModalidadPastillero Modalidad);
