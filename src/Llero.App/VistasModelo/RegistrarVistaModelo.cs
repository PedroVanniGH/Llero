using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Servicios;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Pantalla para crear una cuenta. Pide lo que pide la API (/api/autenticacion/registrar):
/// nombre completo, email, contraseña y, opcionalmente, si también es cuidador o profesional.
/// Si sale bien, la API ya devuelve la sesión iniciada.
/// </summary>
public partial class RegistrarVistaModelo : ObservableObject
{
    private readonly IServicioAutenticacion _autenticacion;

    [ObservableProperty]
    private string _nombreCompleto = string.Empty;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _contrasena = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBotonContrasena))]
    private bool _ocultarContrasena = true;

    // Toda cuenta es Paciente; estos roles se suman si la persona también cuida a alguien o es profesional.
    [ObservableProperty] private bool _tambienCuidador;
    [ObservableProperty] private bool _tambienProfesional;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoEstaCargando))]
    [NotifyCanExecuteChangedFor(nameof(RegistrarCommand))]
    private bool _estaCargando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    public bool NoEstaCargando => !EstaCargando;
    public bool HayError => MensajeError.Length > 0;
    public string TextoBotonContrasena => OcultarContrasena ? "Mostrar" : "Ocultar";

    public RegistrarVistaModelo(IServicioAutenticacion autenticacion)
    {
        _autenticacion = autenticacion;
    }

    [RelayCommand]
    private void AlternarContrasena()
    {
        OcultarContrasena = !OcultarContrasena;
    }

    [RelayCommand(CanExecute = nameof(NoEstaCargando))]
    private async Task RegistrarAsync()
    {
        MensajeError = string.Empty;

        if (string.IsNullOrWhiteSpace(NombreCompleto) || string.IsNullOrWhiteSpace(Email) || string.IsNullOrEmpty(Contrasena))
        {
            MensajeError = "Completá tu nombre, tu email y una contraseña.";
            return;
        }

        EstaCargando = true;
        try
        {
            var rolesAdicionales = new List<TipoVinculo>();
            if (TambienCuidador)
                rolesAdicionales.Add(TipoVinculo.Cuidador);
            if (TambienProfesional)
                rolesAdicionales.Add(TipoVinculo.Profesional);

            await _autenticacion.RegistrarAsync(NombreCompleto.Trim(), Email.Trim(), Contrasena, rolesAdicionales);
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
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
