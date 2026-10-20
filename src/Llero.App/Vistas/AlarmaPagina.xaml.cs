using Llero.App.VistasModelo;

namespace Llero.App.Vistas;

public partial class AlarmaPagina : ContentPage
{
    // La vista-modelo llega por inyección de dependencias (se registra en MauiProgram).
    // El Shell le pasa los parámetros de navegación porque implementa IQueryAttributable.
    public AlarmaPagina(AlarmaVistaModelo vistaModelo)
    {
        InitializeComponent();
        BindingContext = vistaModelo;
    }
}
