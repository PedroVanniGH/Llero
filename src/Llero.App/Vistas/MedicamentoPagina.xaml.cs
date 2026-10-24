using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class MedicamentoPagina : ContentPage
{
    // Recibe el perfil y, si se edita, el medicamento, por los parámetros de navegación (IQueryAttributable).
    public MedicamentoPagina(MedicamentoVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }
}
