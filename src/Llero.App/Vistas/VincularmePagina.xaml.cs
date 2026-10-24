using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class VincularmePagina : ContentPage
{
    public VincularmePagina(VincularmeVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }
}
