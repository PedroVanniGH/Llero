using Llero.App.Modelos;

namespace Llero.App.VistasModelo;

/// <summary>Una persona vinculada a un perfil, con su tipo en texto: "Cuidador · desde el 10/10/2026".</summary>
public class FilaVinculo
{
    public VinculoInfo Vinculo { get; }
    public string Nombre => Vinculo.Nombre;
    public string Iniciales { get; }
    public string Detalle { get; }

    public FilaVinculo(VinculoInfo vinculo)
    {
        Vinculo = vinculo;
        Iniciales = TextosDePerfil.Iniciales(vinculo.Nombre);
        var desde = DateTime.SpecifyKind(vinculo.Desde, DateTimeKind.Utc).ToLocalTime();
        Detalle = $"{TextosDePerfil.NombreTipo(vinculo.Tipo)} · desde el {desde:dd/MM/yyyy}";
    }
}
