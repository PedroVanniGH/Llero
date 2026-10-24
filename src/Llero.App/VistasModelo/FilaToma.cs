using Llero.App.Controles;
using Llero.App.Modelos;
using Llero.App.Servicios;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>Una toma del historial, con los textos listos: "Magnesio", "Tarde · 16:00 · tomada a las 16:20".</summary>
public class FilaToma
{
    public TomaInfo Toma { get; }
    public Medicamento Dibujo { get; }
    public string Nombre => Toma.NombreMedicamento;
    public string Detalle { get; }
    public EstadoToma Estado => Toma.Estado;

    public FilaToma(TomaInfo toma)
    {
        Toma = toma;
        Dibujo = MedicamentoParaDibujar.Muestra(toma.Color, toma.Forma);

        var detalle = $"{TextosPastillero.NombreMomento(toma.ParteDelDia)} · {TextosDeToma.HoraLocal(toma.FechaHoraProgramada)}";
        if (toma.FechaHoraReal is { } real && toma.Estado == EstadoToma.Tomada)
            detalle += $" · tomada a las {TextosDeToma.HoraLocal(real)}";
        Detalle = $"{toma.Dosis} · {detalle}";
    }
}
