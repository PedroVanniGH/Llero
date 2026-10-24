namespace Llero.App.VistasModelo;

/// <summary>
/// Cómo se muestra y se lee un código de invitación. Tiene 8 caracteres; para leerlo mejor se muestra en
/// dos grupos de 4 ("K7PX·4QR2"). Al escribirlo se aceptan minúsculas, espacios y guiones: se limpian acá.
/// </summary>
public static class CodigoParaMostrar
{
    public const int Largo = 8;

    /// <summary>Saca todo lo que no sea letra o número y pasa a mayúsculas: "k7px-4qr2" → "K7PX4QR2".</summary>
    public static string Limpiar(string? texto)
    {
        return string.Concat((texto ?? string.Empty).Where(char.IsLetterOrDigit)).ToUpperInvariant();
    }

    /// <summary>"K7PX4QR2" → "K7PX·4QR2".</summary>
    public static string Formatear(string texto)
    {
        var limpio = Limpiar(texto);
        return limpio.Length == Largo ? $"{limpio[..4]}·{limpio[4..]}" : limpio;
    }
}
