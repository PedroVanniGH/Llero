using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;

namespace Llero.App.VistasModelo;

/// <summary>
/// Crear, renombrar o borrar un perfil a cargo: alguien sin cuenta propia (por ejemplo, un hijo) que maneja
/// por completo el titular. Sin <see cref="ParametroPerfil"/> es para crear uno nuevo.
/// </summary>
public partial class PerfilACargoVistaModelo : ObservableObject, IQueryAttributable
{
    public const string ParametroPerfil = "perfil";

    private readonly IServicioPerfiles _perfiles;
    private PerfilResumen? _perfil;

    [ObservableProperty] private string _titulo = "Nuevo perfil a cargo";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Iniciales))]
    private string _nombre = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsEdicion))]
    private bool _esNuevo = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GuardarCommand), nameof(BorrarCommand))]
    private bool _estaOcupado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    public bool EsEdicion => !EsNuevo;
    public bool HayError => MensajeError.Length > 0;
    public string Iniciales => TextosDePerfil.Iniciales(Nombre);
    private bool NoEstaOcupado => !EstaOcupado;

    public PerfilACargoVistaModelo(IServicioPerfiles perfiles)
    {
        _perfiles = perfiles;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(ParametroPerfil, out var valor) && valor is PerfilResumen perfil)
        {
            _perfil = perfil;
            EsNuevo = false;
            Titulo = "Perfil a cargo";
            Nombre = perfil.Nombre;
        }
    }

    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
    private async Task GuardarAsync()
    {
        MensajeError = string.Empty;
        if (string.IsNullOrWhiteSpace(Nombre))
        {
            MensajeError = "Escribí el nombre.";
            return;
        }

        await EjecutarAsync(async () =>
        {
            if (_perfil is null)
                await _perfiles.CrearACargoAsync(Nombre.Trim());
            else
                await _perfiles.CambiarNombreAsync(_perfil.Id, Nombre.Trim());

            await Shell.Current.GoToAsync("..");
        });
    }

    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
    private async Task BorrarAsync()
    {
        if (_perfil is null)
            return;

        bool confirma = await Shell.Current.DisplayAlertAsync(
            $"¿Borrar el perfil de {_perfil.Nombre}?",
            "Se borran su pastillero, sus medicamentos y su historial. No se puede deshacer.",
            "Borrar", "Cancelar");
        if (!confirma)
            return;

        await EjecutarAsync(async () =>
        {
            await _perfiles.BorrarAsync(_perfil.Id);
            await Shell.Current.GoToAsync("..");
        });
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    private async Task EjecutarAsync(Func<Task> accion)
    {
        EstaOcupado = true;
        try
        {
            await accion();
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
}
