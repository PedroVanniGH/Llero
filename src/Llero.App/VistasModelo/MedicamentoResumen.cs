using Llero.App.Modelos;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Lo que se muestra de un medicamento en una tarjeta de "Tus pastillas" o en una lista.
/// Prepara los textos para que la vista no tenga lógica: la pastilla dibujada siempre va acompañada
/// del nombre, la dosis y el stock en texto (la información nunca depende solo del color).
/// </summary>
public class MedicamentoResumen
{
    /// <summary>El medicamento, para que <see cref="Controles.VistaPastilla"/> dibuje su forma y su color.</summary>
    public Medicamento Medicamento { get; }

    /// <summary>Los datos de la API (con el Id real), o null si el medicamento no vino de la API.</summary>
    public MedicamentoInfo? Info { get; }

    public string Nombre { get; }
    public string Dosis { get; }

    /// <summary>Por ejemplo: "1 perla · Ovalada".</summary>
    public string Detalle { get; }

    /// <summary>"Stock: 20" o, si llegó al umbral de reposición, "Quedan 3".</summary>
    public string TextoStock { get; }

    public bool HayQueReponer { get; }
    public bool StockSuficiente => !HayQueReponer;

    /// <summary>Lo indicó un profesional en una receta.</summary>
    public bool FueIndicadoPorProfesional => Info?.FueIndicadoPorProfesional == true;

    public MedicamentoResumen(Medicamento medicamento)
    {
        Medicamento = medicamento;
        Nombre = medicamento.Nombre;
        Dosis = medicamento.Dosis;
        // El tipo (pastilla, cápsula...) no se muestra: la API todavía no lo guarda. La forma sí.
        Detalle = $"{medicamento.Dosis} · {NombreForma(medicamento.Forma)}";
        HayQueReponer = medicamento.Stock <= medicamento.UmbralReposicion;
        TextoStock = HayQueReponer ? $"Quedan {medicamento.Stock}" : $"Stock: {medicamento.Stock}";
    }

    /// <summary>Por ejemplo "Cada 8 horas · 3 tomas por día · Todos los días" (vacío si no vino de la API).</summary>
    public string Horario { get; } = string.Empty;

    public MedicamentoResumen(MedicamentoInfo info) : this(MedicamentoParaDibujar.Desde(info))
    {
        Info = info;
        Horario = $"{TextosDeMedicamento.Horario(info.IntervaloHoras, info.TomasPorJornada)} · {TextosDeMedicamento.Dias(info.DiasDeLaSemana)}";
    }

    public static string NombreForma(FormaMedicamento forma) => forma switch
    {
        FormaMedicamento.Redonda => "Redonda",
        FormaMedicamento.Ovalada => "Ovalada",
        FormaMedicamento.Oblonga => "Oblonga",
        FormaMedicamento.Capsula => "Cápsula",
        _ => "Otra forma"
    };
}
