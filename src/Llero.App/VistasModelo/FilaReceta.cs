using Llero.App.Modelos;

namespace Llero.App.VistasModelo;

/// <summary>
/// Una receta en la lista: quién la emitió, cuándo, qué medicamentos tiene y su estado escrito
/// ("Pendiente de aplicar", "Aplicada" o "Anulada"), así no depende solo del color.
/// </summary>
public class FilaReceta
{
    public RecetaInfo Receta { get; }
    public string Profesional { get; }
    public string Fecha { get; }
    public string Medicamentos { get; }
    public string Estado { get; }
    public bool EstaPendiente => Receta.EstaPendienteDeAplicar;
    public bool EstaAplicada => Receta.EstaAplicada && !Receta.EstaAnulada;
    public bool EstaAnulada => Receta.EstaAnulada;

    public FilaReceta(RecetaInfo receta)
    {
        Receta = receta;
        Profesional = receta.ProfesionalNombre;
        var emision = DateTime.SpecifyKind(receta.FechaHoraEmision, DateTimeKind.Utc).ToLocalTime();
        Fecha = $"Emitida el {emision:dd/MM/yyyy}";
        Medicamentos = string.Join(", ", receta.Indicaciones.Select(i => i.NombreMedicamento));
        Estado = TextoEstado(receta);
    }

    public static string TextoEstado(RecetaInfo receta)
    {
        if (receta.EstaAnulada)
            return "Anulada";

        return receta.EstaAplicada ? "Aplicada" : "Pendiente de aplicar";
    }
}
