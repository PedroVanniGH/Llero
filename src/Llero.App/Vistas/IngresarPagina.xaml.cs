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
}
