using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class AsignarCasilleroPagina : ContentPage
{
    private readonly AsignarCasilleroVistaModelo _vistaModelo;
    private bool _yaSeMostro;

    public AsignarCasilleroPagina(AsignarCasilleroVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = _vistaModelo = vistaModelo;
    }

    // La primera vez carga el ViewModel al recibir los parámetros; al volver de editar un medicamento se recarga.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_yaSeMostro)
            await _vistaModelo.CargarAsync();
        _yaSeMostro = true;
    }
}
