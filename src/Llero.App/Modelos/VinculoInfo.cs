using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

/// <summary>Una persona vinculada a un perfil, para que el titular sepa quién es y pueda desvincularla.</summary>
public record VinculoInfo(string UsuarioId, string Nombre, string Email, TipoVinculo Tipo, DateTime Desde);
