using System.Security.Cryptography;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Código que el paciente comparte para que otra persona se vincule como cuidador o profesional.
/// Vence a las 24 horas de creado y se puede usar una sola vez.
/// </summary>
public class CodigoInvitacion
{
    public const int Largo = 8;
    public const int HorasDeVigencia = 24;

    // Sin 0/O ni 1/I/L, que se confunden al dictar o copiar el código a mano.
    public const string CaracteresPermitidos = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public Guid Id { get; private set; }

    /// <summary>El perfil al que invita: quien lo acepta queda vinculado a este perfil.</summary>
    public Guid PerfilId { get; private set; }

    public string Texto { get; private set; }
    public TipoVinculo Tipo { get; private set; }
    public DateTime FechaHoraCreacion { get; private set; }
    public DateTime FechaHoraVencimiento => FechaHoraCreacion.AddHours(HorasDeVigencia);

    /// <summary>Cuándo se usó el código; null si todavía no se usó.</summary>
    public DateTime? FechaHoraUso { get; private set; }

    public bool FueUsado => FechaHoraUso is not null;

    /// <summary>
    /// Crea un código con un texto ya conocido (por ejemplo, al leerlo de la base).
    /// Para uno nuevo usar <see cref="Generar"/>.
    /// </summary>
    /// <exception cref="DatoInvalidoException">Si el texto no tiene el formato de un código.</exception>
    public CodigoInvitacion(Guid perfilId, string texto, TipoVinculo tipo, DateTime fechaHoraCreacion)
    {
        var normalizado = Normalizar(texto);

        if (normalizado.Length != Largo || normalizado.Any(c => !CaracteresPermitidos.Contains(c)))
            throw new DatoInvalidoException($"El código de invitación tiene que tener {Largo} letras o números.");

        Id = Guid.NewGuid();
        PerfilId = perfilId;
        Texto = normalizado;
        Tipo = tipo;
        FechaHoraCreacion = fechaHoraCreacion;
        FechaHoraUso = null;
    }

    private CodigoInvitacion()
    {
        Texto = null!;
    }

    /// <summary>
    /// Genera un código nuevo al azar. Usa un generador criptográfico (y no Random)
    /// para que no se pueda adivinar un código a partir de otros.
    /// </summary>
    public static CodigoInvitacion Generar(Guid perfilId, TipoVinculo tipo, DateTime ahora)
    {
        var texto = RandomNumberGenerator.GetString(CaracteresPermitidos, Largo);
        return new CodigoInvitacion(perfilId, texto, tipo, ahora);
    }

    /// <summary>
    /// Pasa el texto a mayúsculas y le saca espacios y guiones, así el usuario puede escribirlo
    /// como "abcd-2345" o "ABCD 2345" y se compara igual.
    /// </summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        return new string(texto.Where(c => c != ' ' && c != '-').ToArray()).ToUpperInvariant();
    }

    /// <summary>Indica si el código todavía se puede usar en ese momento.</summary>
    public bool EstaVigente(DateTime ahora)
    {
        return !FueUsado && ahora < FechaHoraVencimiento;
    }

    /// <summary>
    /// Marca el código como usado. Después de esto ya no sirve para otra persona.
    /// </summary>
    /// <exception cref="CodigoYaUsadoException">Si el código ya se había usado.</exception>
    /// <exception cref="CodigoVencidoException">Si pasaron las 24 horas de vigencia.</exception>
    public void Usar(DateTime ahora)
    {
        // Primero "ya usado": si se usó y además venció, el mensaje más útil es que ya se usó.
        if (FueUsado)
            throw new CodigoYaUsadoException();

        if (ahora >= FechaHoraVencimiento)
            throw new CodigoVencidoException(FechaHoraVencimiento);

        FechaHoraUso = ahora;
    }
}
