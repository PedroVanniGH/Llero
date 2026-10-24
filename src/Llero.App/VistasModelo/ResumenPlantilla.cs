using Llero.App.Modelos;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>Una plantilla guardada, con su detalle en texto ("12 pastillas · 3 medicamentos · Semanal").</summary>
public class ResumenPlantilla
{
    public PlantillaPastilleroInfo Info { get; }
    public string Nombre => Info.Nombre;
    public string Detalle { get; }

    public ResumenPlantilla(PlantillaPastilleroInfo info)
    {
        Info = info;
        int pastillas = info.Colocaciones.Count;
        int medicamentos = info.Colocaciones.Select(c => c.MedicamentoId).Distinct().Count();
        string dias = info.Modalidad == ModalidadPastillero.Semanal ? "Semanal" : "Diario";
        Detalle = $"{pastillas} {(pastillas == 1 ? "pastilla" : "pastillas")} · {medicamentos} {(medicamentos == 1 ? "medicamento" : "medicamentos")} · {dias}";
    }
}
