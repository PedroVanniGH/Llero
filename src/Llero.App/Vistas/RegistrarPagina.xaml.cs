using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class RegistrarPagina : ContentPage
{
    public RegistrarPagina(RegistrarVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }
}
