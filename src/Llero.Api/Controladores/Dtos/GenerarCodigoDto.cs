using Llero.Dominio.Entidades;

namespace Llero.Api.Controladores.Dtos;

/// <summary>Con qué rol va a entrar quien acepte el código.</summary>
public record GenerarCodigoDto(TipoVinculo Tipo);
