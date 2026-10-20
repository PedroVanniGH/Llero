using System.ComponentModel.DataAnnotations;

namespace Llero.Api.Controladores.Dtos;

/// <summary>Unidades a agregar al stock actual, no el total que muestra la pantalla.</summary>
public record CargarStockDto([Required, Range(1, int.MaxValue)] int? Cantidad);
