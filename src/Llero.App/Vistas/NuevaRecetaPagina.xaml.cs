using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class NuevaRecetaPagina : ContentPage
{
    public NuevaRecetaPagina(NuevaRecetaVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }
}
