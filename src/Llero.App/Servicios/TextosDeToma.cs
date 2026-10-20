using Llero.App.Servicios.Dtos;
using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>
/// Textos para mostrar una toma (en el PDF, en las notificaciones y en las pantallas). El estado siempre
/// se escribe con palabras: la información nunca depende solo del color (accesibilidad).
/// </summary>
public static class TextosDeToma
{
    public static string Estado(EstadoToma estado) => estado switch
    {
        EstadoToma.Pendiente => "Pendiente",
        EstadoToma.Pospuesta => "Pospuesta",
        EstadoToma.Tomada => "Tomada",
        EstadoToma.NoTomada => "No tomada",
        EstadoToma.SinConfirmar => "Sin confirmar",
        _ => estado.ToString()
    };

    /// <summary>Por ejemplo "Enalapril 10 mg".</summary>
    public static string Medicamento(TomaDto toma) => $"{toma.NombreMedicamento} {toma.Dosis}".Trim();

    /// <summary>Una hora UTC de la API en la hora del celular, por ejemplo "08:30".</summary>
    public static string HoraLocal(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm");
}
