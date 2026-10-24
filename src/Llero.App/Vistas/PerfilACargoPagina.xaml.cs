using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class PerfilACargoPagina : ContentPage
{
    // Si se edita, recibe el perfil por los parámetros de navegación (IQueryAttributable).
    public PerfilACargoPagina(PerfilACargoVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }
}
