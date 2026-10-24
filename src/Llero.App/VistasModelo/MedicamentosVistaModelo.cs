using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;

namespace Llero.App.VistasModelo;

/// <summary>
/// Pestaña Medicamentos: los medicamentos activos del perfil elegido, con su horario y su stock en texto.
/// El titular puede agregar y editar; el cuidador y el profesional solo los ven.
/// </summary>
public partial class MedicamentosVistaModelo : ObservableObject
{
    private readonly PerfilElegido _perfilElegido;
    private readonly IServicioMedicamentos _medicamentos;

    [ObservableProperty] private string _titulo = "Medicamentos";
    [ObservableProperty] private bool _puedeEditar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstaVacio))]
    private bool _estaCargando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError), nameof(EstaVacio))]
    private string _mensajeError = string.Empty;

    public ObservableCollection<MedicamentoResumen> Medicamentos { get; } = new();

    public bool HayError => MensajeError.Length > 0;
    public bool EstaVacio => Medicamentos.Count == 0 && !EstaCargando && !HayError;

    public MedicamentosVistaModelo(PerfilElegido perfilElegido, IServicioMedicamentos medicamentos)
    {
        _perfilElegido = perfilElegido;
        _medicamentos = medicamentos;
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        MensajeError = string.Empty;
        EstaCargando = true;
        try
        {
            await _perfilElegido.AsegurarAsync();
            var perfil = _perfilElegido.Actual;
            Medicamentos.Clear();
            if (perfil is null)
                return;

            Titulo = perfil.EsPropio ? "Tus medicamentos" : $"Medicamentos de {perfil.Nombre}";
            PuedeEditar = perfil.PuedeEditarPastillero;

            var lista = await _medicamentos.ListarAsync(perfil.Id);
            foreach (var medicamento in lista.Where(m => !m.EstaDeBaja).OrderBy(m => m.Nombre))
                Medicamentos.Add(new MedicamentoResumen(medicamento));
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
        if (_perfilElegido.Actual is not { } perfil)
            return;

        await Shell.Current.GoToAsync("medicamento", new ShellNavigationQueryParameters
        {
            [MedicamentoVistaModelo.ParametroPerfil] = perfil.Id
        });
    }

    /// <summary>Abre el medicamento para editarlo. Solo el titular: el cuidador y el profesional solo lo ven en la lista.</summary>
    public async Task AbrirAsync(MedicamentoResumen medicamento)
    {
        if (!PuedeEditar || medicamento.Info is null || _perfilElegido.Actual is not { } perfil)
            return;

        await Shell.Current.GoToAsync("medicamento", new ShellNavigationQueryParameters
        {
            [MedicamentoVistaModelo.ParametroPerfil] = perfil.Id,
            [MedicamentoVistaModelo.ParametroMedicamento] = medicamento.Info.Id
        });
    }
}
