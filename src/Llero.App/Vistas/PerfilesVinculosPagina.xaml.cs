using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class PerfilesVinculosPagina : ContentPage
{
    private readonly PerfilesVinculosVistaModelo _vistaModelo;

    public PerfilesVinculosPagina(PerfilesVinculosVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = _vistaModelo = vistaModelo;
    }

    // Se recarga al volver (por ejemplo, después de crear un perfil a cargo o de vincularse con un código).
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vistaModelo.CargarCommand.ExecuteAsync(null);
    }

    private async void AlTocarPerfil(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: FilaPerfil fila })
            await _vistaModelo.VerPerfilAsync(fila);
    }
}
