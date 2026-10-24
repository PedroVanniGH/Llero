using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Mi cuenta: los datos de la sesión y los roles. Paciente es fijo (toda cuenta lo tiene); Cuidador y
/// Profesional se prenden y apagan. Quitar un rol con vínculos de ese tipo pide confirmación: la API responde
/// <see cref="ConfirmacionNecesariaException"/> con los perfiles afectados y, si el usuario acepta, se repite
/// confirmado. Si algo falla o se cancela, el interruptor vuelve a como estaba.
/// </summary>
public partial class MiCuentaVistaModelo : ObservableObject
{
    private const string Cuidador = nameof(TipoVinculo.Cuidador);
    private const string Profesional = nameof(TipoVinculo.Profesional);

    private readonly IServicioVinculos _vinculos;
    private readonly PerfilElegido _perfilElegido;

    // Mientras se cargan o se revierten los interruptores desde el código, no se llama a la API.
    private bool _ajustando;

    [ObservableProperty] private string _nombre = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private bool _esCuidador;
    [ObservableProperty] private bool _esProfesional;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeCambiar))]
    private bool _estaOcupado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    public bool HayError => MensajeError.Length > 0;
    public bool PuedeCambiar => !EstaOcupado;

    public MiCuentaVistaModelo(IServicioVinculos vinculos, IServicioAutenticacion autenticacion, PerfilElegido perfilElegido)
    {
        _vinculos = vinculos;
        _perfilElegido = perfilElegido;
        Nombre = autenticacion.SesionActual?.Nombre ?? string.Empty;
        Email = autenticacion.SesionActual?.Email ?? string.Empty;
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        MensajeError = string.Empty;
        EstaOcupado = true;
        try
        {
            MostrarRoles(await _vinculos.ObtenerRolesAsync());
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    // Los genera [ObservableProperty]: se llaman cuando el usuario mueve un interruptor.
    partial void OnEsCuidadorChanged(bool value) => _ = CambiarRolAsync(TipoVinculo.Cuidador, value);

    partial void OnEsProfesionalChanged(bool value) => _ = CambiarRolAsync(TipoVinculo.Profesional, value);

    private async Task CambiarRolAsync(TipoVinculo rol, bool activar)
    {
        if (_ajustando)
            return;

        MensajeError = string.Empty;
        EstaOcupado = true;
        try
        {
            var roles = activar ? await _vinculos.AgregarRolAsync(rol) : await QuitarAsync(rol);
            if (roles is not null)
                MostrarRoles(roles);
            else
                Revertir(rol, activar);
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
            Revertir(rol, activar);
        }
        finally
        {
            EstaOcupado = false;
        }

        await ActualizarPerfilesAsync();
    }

    // Quitar un rol puede desvincular perfiles: se actualiza la lista del selector. Si falla, el Inicio lo reintenta al abrirse.
    private async Task ActualizarPerfilesAsync()
    {
        try
        {
            await _perfilElegido.ActualizarAsync();
        }
        catch (ErrorDeApiException)
        {
        }
    }

    // Devuelve los roles nuevos, o null si el usuario no confirmó.
    private async Task<IReadOnlyList<string>?> QuitarAsync(TipoVinculo rol)
    {
        try
        {
            return await _vinculos.QuitarRolAsync(rol, confirmado: false);
        }
        catch (ConfirmacionNecesariaException ex)
        {
            var perfiles = string.Join(", ", ex.PerfilesAfectados);
            bool confirma = await Shell.Current.DisplayAlertAsync(
                $"Quitar el rol {TextosDePerfil.NombreTipo(rol)}",
                $"Vas a dejar de estar vinculado a {perfiles}. ¿Continuar?",
                "Continuar", "Cancelar");

            return confirma ? await _vinculos.QuitarRolAsync(rol, confirmado: true) : null;
        }
    }

    private void Revertir(TipoVinculo rol, bool intentoActivar)
    {
        _ajustando = true;
        if (rol == TipoVinculo.Cuidador)
            EsCuidador = !intentoActivar;
        else
            EsProfesional = !intentoActivar;
        _ajustando = false;
    }

    private void MostrarRoles(IReadOnlyList<string> roles)
    {
        _ajustando = true;
        EsCuidador = roles.Contains(Cuidador);
        EsProfesional = roles.Contains(Profesional);
        _ajustando = false;
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
