using Llero.App.Controles;
using Llero.App.Modelos;
using Llero.Dominio.Entidades;

namespace Llero.App.VistasModelo;

/// <summary>
/// Adapta un PastilleroInfo de la API al <see cref="Dominio.Entidades.Pastillero"/> que dibuja VistaPastillero.
/// El dominio genera sus propios Ids, así que esta clase recuerda qué CasilleroInfo y qué MedicamentoInfo
/// corresponde a cada cajita y pastilla dibujada: a la API siempre se le mandan los Ids reales.
/// </summary>
public class PastilleroDibujado
{
    // Diccionarios con la entidad como clave: se comparan por referencia (el mismo objeto que dibuja el control).
    private readonly Dictionary<Casillero, CasilleroInfo> _casilleros = new();
    private readonly Dictionary<Medicamento, MedicamentoInfo> _medicamentos = new();

    public PastilleroInfo Info { get; }
    public Pastillero Pastillero { get; }

    /// <summary>
    /// La grilla física si la distribución es personalizada; null si es la generada por Llero, que se dibuja
    /// como siempre (sus posiciones coinciden con días en columnas y momentos en filas).
    /// </summary>
    public GrillaPastillero? Grilla { get; }

    public PastilleroDibujado(PastilleroInfo info)
    {
        Info = info;
        var horas = info.Momentos.ToDictionary(m => m.Parte, m => m.HoraConfigurada);
        Pastillero = new Pastillero(info.PerfilId, info.Nombre, info.Diseno, info.Modalidad, horas);

        // El mismo medicamento puede estar en varias cajitas: se arma una sola entidad por medicamento.
        var entidades = new Dictionary<Guid, Medicamento>();
        foreach (var casilleroInfo in info.Casilleros)
        {
            var parte = info.Momentos.First(m => m.Id == casilleroInfo.MomentoId).Parte;
            var casillero = Pastillero.Casilleros.First(c => c.Dia == casilleroInfo.Dia && c.Momento.Parte == parte);
            _casilleros[casillero] = casilleroInfo;

            foreach (var medicamentoInfo in casilleroInfo.Medicamentos)
            {
                if (!entidades.TryGetValue(medicamentoInfo.Id, out var medicamento))
                {
                    medicamento = MedicamentoParaDibujar.Desde(medicamentoInfo);
                    entidades[medicamentoInfo.Id] = medicamento;
                    _medicamentos[medicamento] = medicamentoInfo;
                }

                Pastillero.AgregarMedicamento(casillero.Dia, parte, medicamento);
            }
        }

        Grilla = ArmarGrilla(info.Distribucion);
    }

    // Las posiciones se usan tal como vienen de la API: solo se cambia cada CasilleroId por la cajita dibujada.
    private GrillaPastillero? ArmarGrilla(DistribucionPastilleroInfo? distribucion)
    {
        if (distribucion is not { Tipo: TipoDistribucionPastillero.Personalizada })
            return null;

        var posiciones = distribucion.Posiciones
            .Select(p => (Casillero: CasilleroDe(p.CasilleroId), p.Fila, p.Columna))
            .Where(p => p.Casillero is not null)
            .Select(p => (p.Casillero!, p.Fila, p.Columna));

        return new GrillaPastillero(distribucion.Filas, distribucion.Columnas, distribucion.Forma,
            distribucion.LugaresLibres, posiciones);
    }

    /// <summary>Los datos reales (con el Id de la API) de una cajita dibujada.</summary>
    public CasilleroInfo InfoDe(Casillero casillero) => _casilleros[casillero];

    /// <summary>Los datos reales (con el Id de la API) de una pastilla dibujada.</summary>
    public MedicamentoInfo InfoDe(Medicamento medicamento) => _medicamentos[medicamento];

    /// <summary>La cajita dibujada que corresponde a un casillero de la API, o null si ya no existe.</summary>
    public Casillero? CasilleroDe(Guid casilleroId)
    {
        return _casilleros.FirstOrDefault(par => par.Value.Id == casilleroId).Key;
    }
}
