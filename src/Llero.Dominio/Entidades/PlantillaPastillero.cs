using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>Una copia de la configuración y colocaciones; no copia medicamentos ni su stock.</summary>
public class PlantillaPastillero
{
    private readonly List<MomentoPlantilla> _momentos = new();
    private readonly List<ColocacionPlantilla> _colocaciones = new();
    public Guid Id { get; private set; }
    public Guid PerfilId { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public DisenoPastillero Diseno { get; private set; }
    public ModalidadPastillero Modalidad { get; private set; }
    public TipoDistribucionPastillero TipoDistribucion { get; private set; }
    public FormaPastillero Forma { get; private set; }
    public int? FilasPersonalizadas { get; private set; }
    public int? ColumnasPersonalizadas { get; private set; }
    public IReadOnlyList<MomentoPlantilla> Momentos => _momentos;
    public IReadOnlyList<ColocacionPlantilla> Colocaciones => _colocaciones;

    private PlantillaPastillero() { }

    public PlantillaPastillero(string nombre, Pastillero origen)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 100)
            throw new DatoInvalidoException("La plantilla necesita un nombre de hasta 100 caracteres.");
        if (origen is null)
            throw new DatoInvalidoException("Falta el pastillero de origen.");
        Id = Guid.NewGuid();
        PerfilId = origen.PerfilId;
        Nombre = nombre.Trim();
        Diseno = origen.Diseno;
        Modalidad = origen.Modalidad;
        TipoDistribucion = origen.TipoDistribucion;
        Forma = origen.Forma;
        FilasPersonalizadas = origen.FilasPersonalizadas;
        ColumnasPersonalizadas = origen.ColumnasPersonalizadas;
        _momentos.AddRange(origen.Momentos.Select(m => new MomentoPlantilla(Guid.NewGuid(), m.Parte, m.HoraConfigurada)));
        _colocaciones.AddRange(origen.Casilleros.SelectMany(c => c.Medicamentos.Select(m =>
            new ColocacionPlantilla(Guid.NewGuid(), c.Dia, c.Momento.Parte, m.Id))));
    }

    public void AplicarEn(Pastillero destino, IReadOnlyCollection<Medicamento> medicamentos)
    {
        if (destino is null || destino.PerfilId != PerfilId)
            throw new DatoInvalidoException("La plantilla y el pastillero tienen que pertenecer al mismo perfil.");
        if (destino.TieneMedicamentos)
            throw new PastilleroConMedicamentosException();
        if (medicamentos is null)
            throw new DatoInvalidoException("Faltan los medicamentos de la plantilla.");

        var porId = medicamentos.Where(m => m.PerfilId == PerfilId).ToDictionary(m => m.Id);
        var horas = _momentos.ToDictionary(m => m.Parte, m => m.Hora);
        // Valida en un candidato antes de tocar el destino: ninguna colocación inválida deja cambios parciales.
        var candidato = new Pastillero(PerfilId, destino.Nombre, Diseno, Modalidad, horas);
        if (TipoDistribucion == TipoDistribucionPastillero.Personalizada)
            candidato.PersonalizarDistribucion(Forma, FilasPersonalizadas!.Value, ColumnasPersonalizadas!.Value);
        foreach (var colocacion in _colocaciones)
        {
            if (!porId.TryGetValue(colocacion.MedicamentoId, out var medicamento))
                throw new DatoInvalidoException("Uno de los medicamentos de la plantilla ya no está disponible en este perfil.");
            candidato.AgregarMedicamento(colocacion.Dia, colocacion.Parte, medicamento);
        }
        destino.AplicarConfiguracionValidada(candidato);
    }
}
