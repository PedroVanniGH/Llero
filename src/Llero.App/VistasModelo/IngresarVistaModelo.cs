using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Servicios;

namespace Llero.App.VistasModelo;

/// <summary>
/// Pantalla de ingreso. [ObservableProperty] genera la propiedad pública (Email, Contrasena, etc.)
/// que avisa a la vista cuando cambia; [RelayCommand] genera el comando (IngresarCommand) que usa el botón.
/// </summary>
public partial class IngresarVistaModelo : ObservableObject
{
    private readonly IServicioAutenticacion _autenticacion;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _contrasena = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBotonContrasena))]
    private bool _ocultarContrasena = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoEstaCargando))]
    [NotifyCanExecuteChangedFor(nameof(IngresarCommand))]
    private bool _estaCargando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    public bool NoEstaCargando => !EstaCargando;
    public bool HayError => MensajeError.Length > 0;

    // El botón dice qué va a hacer, en texto: no depende de un ícono.
    public string TextoBotonContrasena => OcultarContrasena ? "Mostrar" : "Ocultar";

    public IngresarVistaModelo(IServicioAutenticacion autenticacion)
    {
        _autenticacion = autenticacion;
    }

    [RelayCommand]
    private void AlternarContrasena()
    {
        OcultarContrasena = !OcultarContrasena;
    }

    [RelayCommand(CanExecute = nameof(NoEstaCargando))]
    private async Task IngresarAsync()
    {
        MensajeError = string.Empty;

        // Se controla lo mínimo antes de llamar a la API; el resto lo valida la API.
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrEmpty(Contrasena))
        {
            MensajeError = "Completá el email y la contraseña.";
            return;
        }

        EstaCargando = true;
        try
        {
            await _autenticacion.IngresarAsync(Email.Trim(), Contrasena);
            Contrasena = string.Empty;
            await Shell.Current.GoToAsync("//pastillero");
        }
        catch (AutenticacionException ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    private async Task IrARegistroAsync()
    {
        MensajeError = string.Empty;
        await Shell.Current.GoToAsync("registrar");
    }
}
