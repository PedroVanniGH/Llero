using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class RecetaPagina : ContentPage
{
    // Recibe la receta por los parámetros de navegación (IQueryAttributable).
    public RecetaPagina(RecetaVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }
}
