using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Vincularse a otra persona con el código que generó (para cuidarla o atenderla como profesional).
/// El código tiene 8 caracteres y se puede escribir con o sin guion, con espacios o en minúsculas.
/// Si a la cuenta le falta el rol que pide el código, la API responde con <see cref="RolFaltanteException"/>:
/// se ofrece agregar ese rol y volver a intentar.
/// </summary>
public partial class VincularmeVistaModelo : ObservableObject
{
    private readonly IServicioVinculos _vinculos;
    private readonly PerfilElegido _perfilElegido;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoContador))]
    private string _codigo = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(VincularCommand), nameof(AgregarRolYReintentarCommand))]
    private bool _estaOcupado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    // Rol que falta para aceptar el código (null si no falta ninguno).
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FaltaRol), nameof(TextoRolFaltante), nameof(TextoBotonRol))]
    private TipoVinculo? _rolFaltante;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Vinculado))]
    private string _mensajeExito = string.Empty;

    public bool HayError => MensajeError.Length > 0;
    public bool FaltaRol => RolFaltante is not null;
    public bool Vinculado => MensajeExito.Length > 0;
    public string TextoContador => $"{CodigoParaMostrar.Limpiar(Codigo).Length} de {CodigoParaMostrar.Largo} caracteres";
    public string TextoRolFaltante => RolFaltante is { } rol
        ? $"Este código es para un {TextosDePerfil.NombreTipo(rol).ToLowerInvariant()}, y tu cuenta todavía no tiene ese rol."
        : string.Empty;
    public string TextoBotonRol => RolFaltante is { } rol ? $"Agregar rol {TextosDePerfil.NombreTipo(rol)}" : string.Empty;
    private bool NoEstaOcupado => !EstaOcupado;

    public VincularmeVistaModelo(IServicioVinculos vinculos, PerfilElegido perfilElegido)
    {
        _vinculos = vinculos;
        _perfilElegido = perfilElegido;
    }

    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
    private async Task VincularAsync()
    {
        MensajeError = MensajeExito = string.Empty;
        RolFaltante = null;

        if (CodigoParaMostrar.Limpiar(Codigo).Length != CodigoParaMostrar.Largo)
        {
            MensajeError = $"El código tiene {CodigoParaMostrar.Largo} caracteres. Revisá que esté completo.";
            return;
        }

        await AceptarAsync();
    }

    /// <summary>Agrega el rol que pedía el código y vuelve a intentar aceptarlo.</summary>
    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
    private async Task AgregarRolYReintentarAsync()
    {
        if (RolFaltante is not { } rol)
            return;

        MensajeError = string.Empty;
        EstaOcupado = true;
        try
        {
            await _vinculos.AgregarRolAsync(rol);
            RolFaltante = null;
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
            return;
        }
        finally
        {
            EstaOcupado = false;
        }

        await AceptarAsync();
    }

    private async Task AceptarAsync()
    {
        EstaOcupado = true;
        try
        {
            var perfil = await _vinculos.AceptarInvitacionAsync(Codigo);
            await _perfilElegido.ActualizarAsync();
            _perfilElegido.Elegir(_perfilElegido.Todos.FirstOrDefault(p => p.Id == perfil.Id) ?? perfil);
            MensajeExito = $"Listo: te vinculaste con {perfil.Nombre}. Ya podés ver su pastillero.";
            Codigo = string.Empty;
        }
        catch (RolFaltanteException ex)
        {
            // Hija de ErrorDeApiException: va antes, si no la atraparía el catch general.
            RolFaltante = ex.Rol;
        }
        catch (ErrorDeApiException ex)
        {
            // Por ejemplo: el código venció, ya se usó o no existe.
            MensajeError = ex.Message;
        }
        finally
        {
            EstaOcupado = false;
        }
    }

    [RelayCommand]
    private async Task VerPastilleroAsync()
    {
        await Shell.Current.GoToAsync("//pastillero");
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
