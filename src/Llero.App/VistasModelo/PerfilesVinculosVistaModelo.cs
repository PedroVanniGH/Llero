using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.App.Servicios.Api;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Perfiles y vínculos: los perfiles de la cuenta (propio y a cargo), quiénes están vinculados a uno de ellos
/// (cuidadores y profesionales, cada uno con su tipo, y "Desvincular"), los códigos para invitar y los perfiles
/// de otras personas que la cuenta cuida o atiende. Las reglas (solo el titular invita o desvincula) las aplica la API.
/// </summary>
public partial class PerfilesVinculosVistaModelo : ObservableObject
{
    private readonly PerfilElegido _perfilElegido;
    private readonly IServicioVinculos _vinculos;
    private CodigoInvitacionInfo? _codigo;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayError))]
    private string _mensajeError = string.Empty;

    [ObservableProperty] private bool _estaCargando;

    [ObservableProperty] private string _tituloVinculados = "Vinculados";
    [ObservableProperty] private bool _sinVinculados;
    [ObservableProperty] private bool _hayVariosTitulares;

    // Código de invitación generado
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayCodigo))]
    private string _codigoTexto = string.Empty;

    [ObservableProperty] private string _codigoDetalle = string.Empty;

    [ObservableProperty] private bool _cuidaAAlguien;

    /// <summary>Los perfiles de los que la cuenta es titular: el propio y los a cargo.</summary>
    public ObservableCollection<FilaPerfil> Propios { get; } = new();

    /// <summary>Perfiles de otras personas: los que cuida o atiende como profesional.</summary>
    public ObservableCollection<FilaPerfil> DeOtros { get; } = new();

    public ObservableCollection<FilaVinculo> Vinculados { get; } = new();

    /// <summary>Para elegir de qué perfil propio se ven los vínculos (si hay perfiles a cargo).</summary>
    public ListaDeOpciones<Guid> Titulares { get; } = new(unaSola: true, Array.Empty<OpcionDe<Guid>>());

    public bool HayError => MensajeError.Length > 0;
    public bool HayCodigo => CodigoTexto.Length > 0;

    public PerfilesVinculosVistaModelo(PerfilElegido perfilElegido, IServicioVinculos vinculos)
    {
        _perfilElegido = perfilElegido;
        _vinculos = vinculos;
        Titulares.SeleccionCambiada += async (_, _) => await CargarVinculadosAsync();
    }

    private Guid? TitularElegido => Titulares.Elegida?.Valor;

    [RelayCommand]
    private async Task CargarAsync()
    {
        MensajeError = string.Empty;
        EstaCargando = true;
        try
        {
            await _perfilElegido.ActualizarAsync();
            var todos = _perfilElegido.Todos;

            Propios.Clear();
            DeOtros.Clear();
            foreach (var perfil in todos)
                (perfil.Vinculo is null ? Propios : DeOtros).Add(new FilaPerfil(perfil));
            CuidaAAlguien = DeOtros.Count > 0;

            // Si se está mirando un perfil propio o a cargo, se arranca por ese; si no, por el propio.
            var anterior = TitularElegido;
            var inicial = Propios.FirstOrDefault(p => p.Perfil.Id == anterior)?.Perfil
                ?? Propios.FirstOrDefault(p => p.Perfil.Id == _perfilElegido.Actual?.Id)?.Perfil
                ?? Propios.FirstOrDefault()?.Perfil;

            Titulares.Clear();
            foreach (var propio in Propios)
                Titulares.Add(new OpcionDe<Guid>(propio.Perfil.Id, propio.Nombre));
            HayVariosTitulares = Titulares.Count > 1;

            if (inicial is not null)
                Titulares.Elegir(inicial.Id); // dispara SeleccionCambiada y carga los vinculados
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

    private async Task CargarVinculadosAsync()
    {
        Vinculados.Clear();
        CodigoTexto = string.Empty;
        if (TitularElegido is not { } perfilId)
            return;

        var nombre = Propios.First(p => p.Perfil.Id == perfilId).Perfil;
        TituloVinculados = nombre.EsPropio ? "Vinculados a vos" : $"Vinculados a {nombre.Nombre}";
        try
        {
            foreach (var vinculo in (await _vinculos.ObtenerVinculosAsync(perfilId)).OrderBy(v => v.Tipo).ThenBy(v => v.Nombre))
                Vinculados.Add(new FilaVinculo(vinculo));
            SinVinculados = Vinculados.Count == 0;
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
    }

    [RelayCommand]
    private async Task DesvincularAsync(FilaVinculo fila)
    {
        if (TitularElegido is not { } perfilId)
            return;

        bool confirma = await Shell.Current.DisplayAlertAsync(
            $"¿Desvincular a {fila.Nombre}?",
            $"Deja de ver este perfil como {TextosDePerfil.NombreTipo(fila.Vinculo.Tipo).ToLowerInvariant()}. Para volver a vincularse le tenés que dar un código nuevo.",
            "Desvincular", "Cancelar");
        if (!confirma)
            return;

        MensajeError = string.Empty;
        try
        {
            await _vinculos.DesvincularAsync(perfilId, fila.Vinculo.UsuarioId);
            Vinculados.Remove(fila);
            SinVinculados = Vinculados.Count == 0;
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
    }

    [RelayCommand]
    private Task InvitarCuidadorAsync() => GenerarCodigoAsync(TipoVinculo.Cuidador);

    [RelayCommand]
    private Task InvitarProfesionalAsync() => GenerarCodigoAsync(TipoVinculo.Profesional);

    private async Task GenerarCodigoAsync(TipoVinculo tipo)
    {
        if (TitularElegido is not { } perfilId)
            return;

        MensajeError = string.Empty;
        try
        {
            _codigo = await _vinculos.GenerarCodigoAsync(perfilId, tipo);
            var vence = DateTime.SpecifyKind(_codigo.Vence, DateTimeKind.Utc).ToLocalTime();
            CodigoTexto = CodigoParaMostrar.Formatear(_codigo.Texto);
            CodigoDetalle = $"Para un {TextosDePerfil.NombreTipo(tipo).ToLowerInvariant()}. Sirve una sola vez y vence el {vence:dd/MM} a las {vence:HH:mm}.";
        }
        catch (ErrorDeApiException ex)
        {
            MensajeError = ex.Message;
        }
    }

    [RelayCommand]
    private async Task CopiarCodigoAsync()
    {
        if (_codigo is not null)
            await Clipboard.Default.SetTextAsync(_codigo.Texto);
    }

    [RelayCommand]
    private async Task CompartirCodigoAsync()
    {
        if (_codigo is null)
            return;

        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = "Código de Llero",
            Text = $"Mi código para vincularte en Llero es {CodigoTexto}. {CodigoDetalle}"
        });
    }

    /// <summary>Ir a ver un perfil (propio, a cargo o de otra persona): se elige y se vuelve al Inicio.</summary>
    public async Task VerPerfilAsync(FilaPerfil fila)
    {
        _perfilElegido.Elegir(fila.Perfil);
        await Shell.Current.GoToAsync("//pastillero");
    }

    [RelayCommand]
    private async Task IngresarCodigoAsync()
    {
        await Shell.Current.GoToAsync("vincularme");
    }

    [RelayCommand]
    private async Task AgregarACargoAsync()
    {
        await Shell.Current.GoToAsync("perfilacargo");
    }

    public async Task EditarACargoAsync(FilaPerfil fila)
    {
        await Shell.Current.GoToAsync("perfilacargo", new ShellNavigationQueryParameters
        {
            [PerfilACargoVistaModelo.ParametroPerfil] = fila.Perfil
        });
    }

    [RelayCommand]
    private async Task VolverAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
