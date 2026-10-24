using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;

namespace Llero.App.VistasModelo;

/// <summary>
/// Las recetas del perfil elegido, las más nuevas primero (las anuladas también, como historial).
/// El profesional vinculado ve "Nueva receta"; el titular entra a cada una para aplicarla.
/// </summary>
public partial class RecetasVistaModelo : ObservableObject
{
    private readonly PerfilElegido _perfilElegido;
    private readonly IServicioRecetas _recetas;

    [ObservableProperty] private string _titulo = "Recetas";
    [ObservableProperty] private bool _puedeEmitir;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstaVacio))]
    private bool _estaCargando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError), nameof(EstaVacio))]
    private string _mensajeError = string.Empty;

    public ObservableCollection<FilaReceta> Recetas { get; } = new();

    public bool HayError => MensajeError.Length > 0;
    public bool EstaVacio => Recetas.Count == 0 && !EstaCargando && !HayError;

    public RecetasVistaModelo(PerfilElegido perfilElegido, IServicioRecetas recetas)
    {
        _perfilElegido = perfilElegido;
        _recetas = recetas;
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

            Titulo = perfil.EsPropio ? "Tus recetas" : $"Recetas de {perfil.Nombre}";
            PuedeEmitir = perfil.PuedeEmitirRecetas;

            Recetas.Clear();
            foreach (var receta in await _recetas.ListarAsync(perfil.Id))
                Recetas.Add(new FilaReceta(receta));
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            EstaCargando = false;
            OnPropertyChanged(nameof(EstaVacio));
        }
    }

    [RelayCommand]
    private async Task NuevaAsync()
    {
        await Shell.Current.GoToAsync("nuevareceta");
    }

    public async Task AbrirAsync(FilaReceta fila)
    {
        await Shell.Current.GoToAsync("receta", new ShellNavigationQueryParameters
        {
            [RecetaVistaModelo.ParametroReceta] = fila.Receta
        });
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
