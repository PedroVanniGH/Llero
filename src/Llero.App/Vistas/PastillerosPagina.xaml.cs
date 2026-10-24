using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class PastillerosPagina : ContentPage
{
    private readonly PastillerosVistaModelo _vistaModelo;

    public PastillerosPagina(PastillerosVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = _vistaModelo = vistaModelo;
    }

    // Se recarga al volver a la pestaña o después de editar el modelo.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vistaModelo.CargarCommand.ExecuteAsync(null);
    }
}
