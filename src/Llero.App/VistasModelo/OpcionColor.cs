namespace Llero.App.VistasModelo;

/// <summary>
/// Un color de pastilla para elegir. El valor es el código que guarda la API (#RRGGBB) y el texto es el
/// nombre del color: el chip muestra los dos, así no hay que distinguir el color solo a la vista.
/// </summary>
public class OpcionColor : OpcionDe<string>
{
    /// <summary>Los colores del diseño de Figma.</summary>
    public static readonly IReadOnlyList<(string Codigo, string Nombre)> Paleta = new[]
    {
        ("#F4F2EE", "Blanco"),
        ("#F1E2B0", "Crema"),
        ("#D99A2B", "Ámbar"),
        ("#E9A9AE", "Rosa"),
        ("#C93A33", "Rojo"),
        ("#3F6FB5", "Azul"),
        ("#4E9A7A", "Verde")
    };

    public Color Muestra { get; }

    public OpcionColor(string codigo, string nombre) : base(codigo, nombre)
    {
        Muestra = Color.FromArgb(codigo);
    }
}
