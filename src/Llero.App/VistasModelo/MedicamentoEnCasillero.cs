using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Un renglón de la lista "qué hay en este casillero". Prepara los textos a partir del medicamento
/// para que la vista no tenga lógica: el color siempre va acompañado del nombre, la dosis y la forma.
/// </summary>
public class MedicamentoEnCasillero
{
    public string Nombre { get; }
    public string Detalle { get; }
    public Brush Relleno { get; }

    public MedicamentoEnCasillero(Medicamento medicamento)
    {
        Nombre = medicamento.Nombre;
        Detalle = $"{medicamento.Dosis} · {NombreTipo(medicamento.Tipo)} {NombreForma(medicamento.Forma)}".TrimEnd();
        Relleno = new SolidColorBrush(Color.FromArgb(medicamento.Color));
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
