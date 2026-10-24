using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;

namespace Llero.App.VistasModelo;

/// <summary>
/// El profesional emite una receta para el perfil elegido: uno o más medicamentos y observaciones generales.
/// Cada medicamento se completa en un <see cref="FormularioIndicacion"/>.
/// </summary>
public partial class NuevaRecetaVistaModelo : ObservableObject
{
    private readonly PerfilElegido _perfilElegido;
    private readonly IServicioRecetas _recetas;

    [ObservableProperty] private string _paraQuien = string.Empty;
    [ObservableProperty] private string _observaciones = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EmitirCommand))]
    private bool _estaOcupado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    [ObservableProperty] private bool _hayVarios;

    public ObservableCollection<FormularioIndicacion> Medicamentos { get; } = new();

    public bool HayError => MensajeError.Length > 0;
    private bool NoEstaOcupado => !EstaOcupado;

    public NuevaRecetaVistaModelo(PerfilElegido perfilElegido, IServicioRecetas recetas)
    {
        _perfilElegido = perfilElegido;
        _recetas = recetas;
        ParaQuien = perfilElegido.Actual is { } perfil ? $"Para {perfil.Nombre}" : string.Empty;
        Medicamentos.Add(new FormularioIndicacion(1));
    }

    [RelayCommand]
    private void AgregarMedicamento()
    {
        Medicamentos.Add(new FormularioIndicacion(Medicamentos.Count + 1));
        HayVarios = true;
    }

    [RelayCommand]
    private void QuitarMedicamento(FormularioIndicacion formulario)
    {
        if (Medicamentos.Count <= 1)
            return;

        Medicamentos.Remove(formulario);
        for (int i = 0; i < Medicamentos.Count; i++)
            Medicamentos[i].Numero = i + 1;
        HayVarios = Medicamentos.Count > 1;
    }

    [RelayCommand(CanExecute = nameof(NoEstaOcupado))]
    private async Task EmitirAsync()
    {
        MensajeError = string.Empty;
        if (_perfilElegido.Actual is not { } perfil)
            return;

        var indicaciones = new List<DatosIndicacionReceta>();
        foreach (var formulario in Medicamentos)
        {
            if (!formulario.IntentarArmar(out var datos, out var error))
            {
                MensajeError = error;
                return;
            }
            indicaciones.Add(datos!);
        }

        EstaOcupado = true;
        try
        {
            var observaciones = string.IsNullOrWhiteSpace(Observaciones) ? null : Observaciones.Trim();
            await _recetas.EmitirAsync(perfil.Id, indicaciones, observaciones);
            await Shell.Current.DisplayAlertAsync("Receta emitida",
                $"{perfil.Nombre} la va a ver en sus recetas para aplicarla.", "Entendido");
            await Shell.Current.GoToAsync("..");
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

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
