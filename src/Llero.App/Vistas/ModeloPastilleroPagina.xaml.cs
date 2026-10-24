using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class ModeloPastilleroPagina : ContentPage
{
    // Recibe el perfil y, si se edita, el pastillero, por los parámetros de navegación (IQueryAttributable).
    public ModeloPastilleroPagina(ModeloPastilleroVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }
}
