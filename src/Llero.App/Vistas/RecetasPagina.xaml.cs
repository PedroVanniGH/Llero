using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class RecetasPagina : ContentPage
{
    private readonly RecetasVistaModelo _vistaModelo;

    public RecetasPagina(RecetasVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = _vistaModelo = vistaModelo;
    }

    // Se recarga al volver (por ejemplo, después de aplicar, anular o emitir una receta).
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vistaModelo.CargarCommand.ExecuteAsync(null);
    }

    private async void AlTocarReceta(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: FilaReceta fila })
            await _vistaModelo.AbrirAsync(fila);
    }
}
