using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>Una forma de pastilla para elegir, con la pastilla dibujada en el color elegido.</summary>
public class OpcionForma : OpcionDe<FormaMedicamento>
{
    private Medicamento _dibujo;

    /// <summary>La pastilla que se dibuja en el chip. Cambia cuando el usuario elige otro color.</summary>
    public Medicamento Dibujo
    {
        get => _dibujo;
        private set => SetProperty(ref _dibujo, value);
    }

    public OpcionForma(FormaMedicamento forma, string color)
        : base(forma, MedicamentoResumen.NombreForma(forma))
    {
        _dibujo = MedicamentoParaDibujar.Muestra(color, forma);
    }

    public void Pintar(string color)
    {
        Dibujo = MedicamentoParaDibujar.Muestra(color, Valor);
    }
}
