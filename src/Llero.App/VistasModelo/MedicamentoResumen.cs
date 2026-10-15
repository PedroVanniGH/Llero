using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Lo que se muestra de un medicamento en una tarjeta de "Tus pastillas" o en la lista de la cajita.
/// Prepara los textos para que la vista no tenga lógica: la pastilla dibujada siempre va acompañada
/// del nombre, la dosis y el stock en texto (la información nunca depende solo del color).
/// </summary>
public class MedicamentoResumen
{
    /// <summary>El medicamento, para que <see cref="Controles.VistaPastilla"/> dibuje su forma y su color.</summary>
    public Medicamento Medicamento { get; }

    public string Nombre { get; }
    public string Dosis { get; }

    /// <summary>Por ejemplo: "1 unidad · Pastilla redonda".</summary>
    public string Detalle { get; }

    /// <summary>"Stock: 20" o, si llegó al umbral de reposición, "Quedan 3".</summary>
    public string TextoStock { get; }

    public bool HayQueReponer { get; }
    public bool StockSuficiente => !HayQueReponer;

    public MedicamentoResumen(Medicamento medicamento)
    {
        Medicamento = medicamento;
        Nombre = medicamento.Nombre;
        Dosis = medicamento.Dosis;
        Detalle = $"{medicamento.Dosis} · {NombreTipo(medicamento.Tipo)} {NombreForma(medicamento.Forma)}".TrimEnd();
        HayQueReponer = medicamento.Stock <= medicamento.UmbralReposicion;
        TextoStock = HayQueReponer ? $"Quedan {medicamento.Stock}" : $"Stock: {medicamento.Stock}";
    }

    private static string NombreTipo(TipoMedicamento tipo) => tipo switch
    {
        TipoMedicamento.Pastilla => "Pastilla",
        TipoMedicamento.Capsula => "Cápsula",
        TipoMedicamento.Inyeccion => "Inyección",
        TipoMedicamento.Jarabe => "Jarabe",
        _ => "Gotas"
    };

    private static string NombreForma(FormaMedicamento forma) => forma switch
    {
        FormaMedicamento.Redonda => "redonda",
        FormaMedicamento.Ovalada => "ovalada",
        FormaMedicamento.Oblonga => "oblonga",
        FormaMedicamento.Capsula => "tipo cápsula",
        _ => string.Empty
    };
}
