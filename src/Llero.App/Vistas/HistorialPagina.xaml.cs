using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class HistorialPagina : ContentPage
{
    private readonly HistorialVistaModelo _vistaModelo;

    public HistorialPagina(HistorialVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = _vistaModelo = vistaModelo;
    }

    // Se recarga al volver a la pestaña: puede haber cambiado el perfil o haberse respondido una alarma.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vistaModelo.CargarCommand.ExecuteAsync(null);
    }

    // El BindingContext de la fila tocada es su FilaToma.
    private void AlTocarToma(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: FilaToma fila })
            _vistaModelo.AbrirCorreccion(fila);
    }

    // El botón Atrás de Android cierra primero el panel de corrección, si está abierto.
    protected override bool OnBackButtonPressed()
    {
        if (_vistaModelo.HayCorreccion)
        {
            _vistaModelo.CerrarCorreccionCommand.Execute(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }
}
