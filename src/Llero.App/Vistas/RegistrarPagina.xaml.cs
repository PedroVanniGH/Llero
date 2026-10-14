using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class RegistrarPagina : ContentPage
{
    public RegistrarPagina(RegistrarVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }

    // Igual que en IngresarPagina: se cierra el teclado antes de cambiar de pantalla.
    private void AlEnviar(object? sender, EventArgs e)
    {
        foreach (var campo in this.GetVisualTreeDescendants().OfType<Entry>())
            campo.Unfocus();
    }
}
