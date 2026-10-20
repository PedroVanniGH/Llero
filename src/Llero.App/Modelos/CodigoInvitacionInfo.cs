using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>Un código para compartir, como lo devuelve la API. <see cref="Vence"/> está en UTC.</summary>
public record CodigoInvitacionInfo(string Texto, TipoVinculo Tipo, DateTime Vence);
