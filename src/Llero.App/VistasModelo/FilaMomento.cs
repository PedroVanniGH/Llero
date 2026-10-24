using CommunityToolkit.Mvvm.ComponentModel;
using Llero.App.Controles;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Un momento del día en el formulario del pastillero: si está y a qué hora. Hay uno por cada parte del día
/// (mañana, mediodía, tarde y noche), así el pastillero queda con 1 a 4 momentos.
/// </summary>
public partial class FilaMomento : ObservableObject
{
    public ParteDelDia Parte { get; }
    public string Nombre { get; }

    [ObservableProperty] private bool _activo;
    [ObservableProperty] private TimeSpan _hora;

    public FilaMomento(ParteDelDia parte, bool activo, TimeOnly hora)
    {
        Parte = parte;
        Nombre = TextosPastillero.NombreMomento(parte);
        _activo = activo;
        _hora = hora.ToTimeSpan();
    }

    public TimeOnly HoraElegida => TimeOnly.FromTimeSpan(Hora);
}
