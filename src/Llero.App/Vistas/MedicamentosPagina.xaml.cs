using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class MedicamentosPagina : ContentPage
{
    private readonly MedicamentosVistaModelo _vistaModelo;

    public MedicamentosPagina(MedicamentosVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = _vistaModelo = vistaModelo;
    }

    // Cada vez que se vuelve a la pestaña se recarga: puede haber cambiado el perfil elegido o un medicamento.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vistaModelo.CargarCommand.ExecuteAsync(null);
    }

    // El BindingContext de la tarjeta tocada es su MedicamentoResumen.
    private async void AlTocarMedicamento(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: MedicamentoResumen medicamento })
            await _vistaModelo.AbrirAsync(medicamento);
    }
}
