using Llero.App.Modelos;

namespace Llero.App.VistasModelo;

/// <summary>Un perfil en la lista de Perfiles y vínculos: iniciales, nombre y la relación en texto.</summary>
public class FilaPerfil
{
    public PerfilResumen Perfil { get; }
    public string Nombre => Perfil.Nombre;
    public string Iniciales { get; }
    public string Relacion { get; }

    public FilaPerfil(PerfilResumen perfil)
    {
        Perfil = perfil;
        Iniciales = TextosDePerfil.Iniciales(perfil.Nombre);
        Relacion = TextosDePerfil.Relacion(perfil);
    }
}
