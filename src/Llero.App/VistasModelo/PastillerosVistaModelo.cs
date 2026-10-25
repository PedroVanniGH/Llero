using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Controles;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Pestaña Pastilleros: el modelo del pastillero del perfil elegido y las plantillas. Una plantilla guarda cómo
/// está cargado el pastillero y lo vuelve a llenar con un botón ("Reponer"); la API pide que esté vacío.
/// El titular edita; el cuidador y el profesional solo ven.
/// </summary>
public partial class PastillerosVistaModelo : ObservableObject
{
    private readonly PerfilElegido _perfilElegido;
    private readonly IServicioPastilleros _pastilleros;
    private readonly IServicioPlantillas _plantillas;

    [ObservableProperty] private string _titulo = "Pastilleros";
    [ObservableProperty] private bool _puedeEditar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayPastillero), nameof(NoHayPastillero), nameof(Pastillero))]
    private PastilleroDibujado? _dibujado;

    [ObservableProperty] private string _resumen = string.Empty;
    [ObservableProperty] private string _horas = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayPastillero), nameof(NoHayPastillero))]
    private bool _estaCargando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayMensaje))]
    private string _mensaje = string.Empty;

    [ObservableProperty] private bool _sinPlantillas;

    public ObservableCollection<ResumenPlantilla> Plantillas { get; } = new();

    public Pastillero? Pastillero => Dibujado?.Pastillero;
    public bool HayPastillero => Dibujado is not null && !EstaCargando;
    public bool NoHayPastillero => Dibujado is null && !EstaCargando && !HayError;
    public bool HayError => MensajeError.Length > 0;
    public bool HayMensaje => Mensaje.Length > 0;

    public PastillerosVistaModelo(PerfilElegido perfilElegido, IServicioPastilleros pastilleros, IServicioPlantillas plantillas)
    {
        _perfilElegido = perfilElegido;
        _pastilleros = pastilleros;
        _plantillas = plantillas;
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        MensajeError = string.Empty;
        EstaCargando = true;
        try
        {
            await _perfilElegido.AsegurarAsync();
            if (_perfilElegido.Actual is not { } perfil)
                return;

            Titulo = perfil.EsPropio ? "Pastilleros" : $"Pastilleros de {perfil.Nombre}";
            PuedeEditar = perfil.PuedeEditarPastillero;

            var pastilleros = await _pastilleros.ListarAsync(perfil.Id);
            MostrarPastillero(pastilleros.Count > 0 ? pastilleros[0] : null);

            Plantillas.Clear();
            foreach (var plantilla in await _plantillas.ListarAsync(perfil.Id))
                Plantillas.Add(new ResumenPlantilla(plantilla));
            SinPlantillas = Plantillas.Count == 0;
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    private async Task EditarModeloAsync()
    {
        if (_perfilElegido.Actual is not { } perfil)
            return;

        var parametros = new ShellNavigationQueryParameters { [ModeloPastilleroVistaModelo.ParametroPerfil] = perfil.Id };
        if (Dibujado is not null)
            parametros[ModeloPastilleroVistaModelo.ParametroPastillero] = Dibujado.Info;

        await Shell.Current.GoToAsync("modelo", parametros);
    }

    /// <summary>Guarda cómo está cargado el pastillero ahora, con el nombre que elija el usuario.</summary>
    [RelayCommand]
    private async Task GuardarPlantillaAsync()
    {
        if (Dibujado is null || _perfilElegido.Actual is not { } perfil)
            return;

        var nombre = await Shell.Current.DisplayPromptAsync(
            "Guardar como plantilla", "¿Qué nombre le ponés? Por ejemplo: Semana normal.",
            "Guardar", "Cancelar", maxLength: 60);
        if (string.IsNullOrWhiteSpace(nombre))
            return;

        await EjecutarAsync(async () =>
        {
            var guardada = await _plantillas.GuardarAsync(perfil.Id, Dibujado.Info.Id, nombre.Trim());
            Plantillas.Insert(0, new ResumenPlantilla(guardada));
            SinPlantillas = false;
            Mensaje = $"Guardaste la plantilla \"{guardada.Nombre}\".";
        });
    }

    /// <summary>"Reponer": vuelve a llenar el pastillero con la plantilla. La API pide que el pastillero esté vacío.</summary>
    [RelayCommand]
    private async Task ReponerAsync(ResumenPlantilla plantilla)
    {
        if (Dibujado is null || _perfilElegido.Actual is not { } perfil)
            return;

        bool confirma = await Shell.Current.DisplayAlertAsync(
            $"¿Reponer con \"{plantilla.Nombre}\"?",
            "Se cargan en el pastillero las pastillas de la plantilla, con sus días, momentos y horas. El pastillero tiene que estar vacío.",
            "Reponer", "Cancelar");
        if (!confirma)
            return;

        await EjecutarAsync(async () =>
        {
            var pastillero = await _plantillas.AplicarAsync(perfil.Id, plantilla.Info.Id, Dibujado.Info.Id);
            MostrarPastillero(pastillero);
            Mensaje = "Listo: el pastillero quedó cargado.";
        });
    }

    private async Task EjecutarAsync(Func<Task> accion)
    {
        MensajeError = Mensaje = string.Empty;
        try
        {
            await accion();
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
    }

    private void MostrarPastillero(PastilleroInfo? info)
    {
        Dibujado = info is null ? null : new PastilleroDibujado(info);
        if (info is null)
            return;

        string dias = info.Modalidad == ModalidadPastillero.Semanal ? "Semanal" : "Diario";
        Resumen = $"{dias} · {info.Momentos.Count} {(info.Momentos.Count == 1 ? "momento" : "momentos")}";
        if (info.Distribucion is { Tipo: TipoDistribucionPastillero.Personalizada } distribucion)
            Resumen += $" · Como el tuyo: {distribucion.Filas} × {distribucion.Columnas}, {distribucion.LugaresLibres} "
                + (distribucion.LugaresLibres == 1 ? "lugar libre" : "lugares libres");
        Horas = string.Join(" · ", info.Momentos.OrderBy(m => m.Parte)
            .Select(m => $"{TextosPastillero.NombreMomento(m.Parte)} {TextosPastillero.Hora(m.HoraConfigurada)}"));
    }
}
