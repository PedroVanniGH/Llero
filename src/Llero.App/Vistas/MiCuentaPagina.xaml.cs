using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class MiCuentaPagina : ContentPage
{
    private readonly MiCuentaVistaModelo _vistaModelo;

    public MiCuentaPagina(MiCuentaVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = _vistaModelo = vistaModelo;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vistaModelo.CargarCommand.ExecuteAsync(null);
    }
}
