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

    // Un perfil a cargo se puede ver o editar; los demás, solo ver.
    private async void AlTocarPerfil(object? sender, TappedEventArgs e)
    {
        if (sender is not BindableObject { BindingContext: FilaPerfil fila })
            return;

        if (!fila.Perfil.EsACargo)
        {
            await _vistaModelo.VerPerfilAsync(fila);
            return;
        }

        const string Ver = "Ver su pastillero";
        const string Editar = "Cambiar el nombre o borrar";
        var eleccion = await DisplayActionSheetAsync(fila.Nombre, "Cancelar", null, Ver, Editar);
        if (eleccion == Ver)
            await _vistaModelo.VerPerfilAsync(fila);
        else if (eleccion == Editar)
            await _vistaModelo.EditarACargoAsync(fila);
    }
}
