using System.ComponentModel.DataAnnotations;
using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

public record PersonalizarDistribucionPastilleroDto(
    [EnumDataType(typeof(FormaPastillero))] FormaPastillero Forma,
    [Range(Pastillero.MinimaDimension, Pastillero.MaximaDimension)] int Filas,
    [Range(Pastillero.MinimaDimension, Pastillero.MaximaDimension)] int Columnas);
