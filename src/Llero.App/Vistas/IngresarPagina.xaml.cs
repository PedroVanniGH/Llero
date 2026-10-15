using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class IngresarPagina : ContentPage
{
    // La vista-modelo llega por inyección de dependencias (se registra en MauiProgram).
    public IngresarPagina(IngresarVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }

    // Evento del botón y del "Enter" del teclado: el comando ya hace el ingreso; acá solo se cierra
    // el teclado antes de cambiar de pantalla. Si Android cambia de pantalla con el teclado abierto,
    // a veces deja un velo gris encima de la pantalla siguiente.
    private void AlEnviar(object? sender, EventArgs e)
    {
        foreach (var campo in this.GetVisualTreeDescendants().OfType<Entry>())
            campo.Unfocus();
    }
}
