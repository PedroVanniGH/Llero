using Llero.App.Modelos;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Textos para mostrar un perfil o un vínculo. La relación siempre se escribe ("Lo cuidás"), no se indica
/// solo con un color o un ícono.
/// </summary>
public static class TextosDePerfil
{
    /// <summary>Qué es este perfil para la cuenta: "Vos", "A tu cargo", "Lo cuidás" o "Tu paciente".</summary>
    public static string Relacion(PerfilResumen perfil)
    {
        if (perfil.EsPropio)
            return "Vos";

        if (perfil.EsACargo)
            return "A tu cargo";

        return perfil.Vinculo == TipoVinculo.Profesional ? "Tu paciente" : "Lo cuidás";
    }

    /// <summary>Por ejemplo "Rosa · Lo cuidás", para el selector de perfil.</summary>
    public static string ParaElegir(PerfilResumen perfil) => $"{perfil.Nombre} · {Relacion(perfil)}";

    public static string NombreTipo(TipoVinculo tipo) => tipo == TipoVinculo.Cuidador ? "Cuidador" : "Profesional";

    /// <summary>"Pedro Vanni" → "PV". Si no hay nombre, "?".</summary>
    public static string Iniciales(string nombre)
    {
        var palabras = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var iniciales = string.Concat(palabras.Take(2).Select(p => char.ToUpperInvariant(p[0])));
        return iniciales.Length > 0 ? iniciales : "?";
    }
}
