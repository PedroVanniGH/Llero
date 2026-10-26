using Llero.Dominio.Reglas;
using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Lo que indicó un profesional para un perfil: una o más <see cref="IndicacionDeReceta"/>.
/// Una vez emitida no se modifica: para cambiarla, el profesional la anula y emite otra.
/// Al aplicarla, el titular del perfil obtiene sus medicamentos, ya ubicados en las cajitas del pastillero,
/// con el nombre, la dosis y el horario bloqueados. Anularla da de baja esos medicamentos, pero la receta
/// y su historial se conservan (baja lógica). La anula el profesional que la emitió o la deja el titular del perfil
/// (por ejemplo, después de desvincularse del profesional).
/// </summary>
public class Receta
{
    /// <summary>Desde cuántas pastillas en una misma cajita se avisa que tal vez no entren en el pastillero físico.</summary>
    public const int PastillasPorCajitaParaAvisar = 5;

    /// <summary>Color con el que se crean los medicamentos: el profesional no sabe cómo es la pastilla de cada marca.</summary>
    public const string ColorPorDefecto = "#FFFFFF";

    private readonly List<IndicacionDeReceta> _indicaciones = new();

    public Guid Id { get; private set; }
    public Guid PerfilId { get; private set; }

    /// <summary>Cuenta del profesional que la emitió.</summary>
    public string ProfesionalUsuarioId { get; private set; }

    public DateTime FechaHoraEmision { get; private set; }
    public string Observaciones { get; private set; }
    public IReadOnlyList<IndicacionDeReceta> Indicaciones => _indicaciones;

    /// <summary>Cuándo la aplicó el paciente; null si todavía no la aplicó.</summary>
    public DateTime? FechaHoraAplicacion { get; private set; }

    /// <summary>Cuándo se anuló; null si sigue vigente. Las anuladas quedan en el historial.</summary>
    public DateTime? FechaHoraAnulacion { get; private set; }

    /// <summary>
    /// true si la terminó el titular del perfil ("Dejada por el paciente"); false si la anuló el profesional.
    /// Las recetas anteriores a este dato quedan en false, y es correcto: hasta entonces solo podía anular el profesional.
    /// </summary>
    public bool LaDejoElPaciente { get; private set; }

    // El estado se deduce de las fechas: un solo lugar para el dato, y además queda cuándo pasó.
    public bool EstaAplicada => FechaHoraAplicacion is not null;
    public bool EstaAnulada => FechaHoraAnulacion is not null;

    private Receta(Guid perfilId, string profesionalUsuarioId, List<IndicacionDeReceta> indicaciones, string observaciones, DateTime ahora)
    {
        Id = Guid.NewGuid();
        PerfilId = perfilId;
        ProfesionalUsuarioId = profesionalUsuarioId;
        _indicaciones = indicaciones;
        Observaciones = observaciones;
        FechaHoraEmision = ahora;
    }

    private Receta()
    {
        ProfesionalUsuarioId = null!;
        Observaciones = null!;
    }

    /// <summary>
    /// Emite una receta para el perfil. Solo puede hacerlo un profesional vinculado al perfil
    /// (nivel de acceso Tratamientos): el titular no se receta a sí mismo, y un cuidador solo mira.
    /// </summary>
    /// <exception cref="AccionNoPermitidaException">Si quien la emite no es profesional de ese perfil.</exception>
    /// <exception cref="DatoInvalidoException">Si no hay indicaciones o las observaciones son muy largas.</exception>
    public static Receta Emitir(
        Perfil perfil,
        string profesionalUsuarioId,
        IEnumerable<IndicacionDeReceta> indicaciones,
        string? observaciones,
        DateTime ahora)
    {
        if (perfil is null)
            throw new DatoInvalidoException("Falta el perfil de la receta.");

        if (perfil.AccesoDe(profesionalUsuarioId) != NivelDeAcceso.Tratamientos)
            throw new AccionNoPermitidaException("Solo un profesional vinculado a este perfil puede emitir recetas.");

        var lista = indicaciones?.ToList() ?? [];
        if (lista.Count == 0 || lista.Any(indicacion => indicacion is null))
            throw new DatoInvalidoException("La receta tiene que tener al menos un medicamento indicado.");

        if (observaciones?.Length > 1000)
            throw new DatoInvalidoException("Las observaciones no pueden superar los 1000 caracteres.");

        return new Receta(perfil.Id, profesionalUsuarioId, lista, observaciones?.Trim() ?? string.Empty, ahora);
    }

    /// <summary>
    /// Revisa si se puede aplicar en ese pastillero y devuelve las advertencias para mostrarle al paciente
    /// antes de confirmar. Los problemas que impiden aplicarla no son advertencias: lanzan excepción.
    /// </summary>
    /// <param name="medicamentosDelPerfil">Los medicamentos que el perfil ya tiene, para avisar posibles repetidos.</param>
    /// <param name="hoy">La fecha de hoy en la hora del usuario.</param>
    /// <exception cref="DatoInvalidoException">Si algo impide aplicarla (falta un momento, ya se aplicó, etc.).</exception>
    public IReadOnlyList<string> Revisar(Pastillero? pastillero, IEnumerable<Medicamento> medicamentosDelPerfil, DateOnly hoy)
    {
        VerificarQueSePuedeAplicar(pastillero, hoy);

        var advertencias = new List<string>
        {
            $"Cargá el stock de las pastillas solicitadas ({string.Join(", ", _indicaciones.Select(i => i.NombreMedicamento))}): se crean sin unidades.",
            "Revisá el color y la forma de cada pastilla: se cargan con un valor por defecto y los podés cambiar."
        };

        var nombresExistentes = medicamentosDelPerfil
            .Where(medicamento => !medicamento.EstaDeBaja)
            .Select(medicamento => medicamento.Nombre)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var indicacion in _indicaciones)
        {
            if (nombresExistentes.Contains(indicacion.NombreMedicamento))
                advertencias.Add($"Ya tenés un medicamento llamado {indicacion.NombreMedicamento}: fijate que no sea el mismo.");

            if (indicacion.FechaInicio > hoy)
                advertencias.Add($"{indicacion.NombreMedicamento} empieza el {indicacion.FechaInicio:dd/MM}: hasta entonces no va a sonar.");

            if (indicacion.TerminoAntesDe(hoy))
                advertencias.Add($"{indicacion.NombreMedicamento} ya terminó el {indicacion.FechaFin:dd/MM}: no va a sonar.");
        }

        // Cajitas que quedarían muy llenas: las que ya tiene el pastillero más las que agrega la receta.
        var agregadasPorCajita = _indicaciones
            .SelectMany(indicacion => CajitasDe(indicacion, pastillero!))
            .GroupBy(cajita => cajita)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Count());

        foreach (var (cajita, agregadas) in agregadasPorCajita)
        {
            var actuales = pastillero!.Casilleros
                .Where(c => c.Dia == cajita.Dia && c.Momento.Parte == cajita.Parte)
                .Sum(c => c.Medicamentos.Count(m => !m.EstaDeBaja));

            if (actuales + agregadas > PastillasPorCajitaParaAvisar)
                advertencias.Add($"La cajita {NombresDeCajita.DeCajita(cajita.Dia, cajita.Parte)} va a tener {actuales + agregadas} pastillas: fijate que entren en tu pastillero.");
        }

        return advertencias;
    }

    /// <summary>
    /// Aplica la receta: crea un medicamento por indicación (con stock 0, color y forma por defecto) y lo ubica
    /// en las cajitas que corresponden. Primero verifica todo y crea todos los medicamentos; recién después
    /// los ubica, así un error no deja la receta aplicada a medias.
    /// </summary>
    /// <returns>Los medicamentos creados, para que la API los guarde.</returns>
    /// <exception cref="AccionNoPermitidaException">Si quien la aplica no es el titular del perfil.</exception>
    /// <exception cref="DatoInvalidoException">Si algo impide aplicarla.</exception>
    public IReadOnlyList<Medicamento> Aplicar(Perfil perfil, string solicitanteId, Pastillero? pastillero, DateOnly hoy, DateTime ahora)
    {
        if (perfil is null || perfil.Id != PerfilId)
            throw new DatoInvalidoException("La receta no corresponde a este perfil.");

        perfil.VerificarQueEsTitular(solicitanteId);
        VerificarQueSePuedeAplicar(pastillero, hoy);

        var creados = _indicaciones
            .Select(indicacion => (Indicacion: indicacion, Medicamento: CrearMedicamento(indicacion)))
            .ToList();

        foreach (var (indicacion, medicamento) in creados)
        {
            foreach (var (dia, parte) in CajitasDe(indicacion, pastillero!))
                pastillero!.AgregarMedicamento(dia, parte, medicamento);
        }

        FechaHoraAplicacion = ahora;
        return creados.Select(creado => creado.Medicamento).ToList();
    }

    /// <summary>
    /// Anula la receta (baja lógica: queda en el historial): saca sus medicamentos de las cajitas y los da de baja,
    /// igual que cuando el paciente da de baja un medicamento a mano. La puede anular el profesional que la emitió
    /// o dejarla el titular del perfil: es su tratamiento, y si se desvinculó del profesional nadie más podría cerrarla.
    /// Hacen lo mismo; solo cambia lo que queda registrado (<see cref="LaDejoElPaciente"/>).
    /// </summary>
    /// <param name="perfil">El perfil de la receta, para saber si quien la pide es su titular.</param>
    /// <param name="medicamentosDeLaReceta">Los medicamentos creados al aplicarla (vacío si no se aplicó).</param>
    /// <param name="pastillero">El pastillero del perfil, para sacar los medicamentos de sus cajitas; null si no tiene.</param>
    /// <returns>Los medicamentos que se dieron de baja, para que la API los guarde.</returns>
    /// <exception cref="AccionNoPermitidaException">Si quien la pide no es quien la emitió ni el titular del perfil.</exception>
    /// <exception cref="DatoInvalidoException">Si el perfil no es el de la receta o si ya estaba anulada.</exception>
    public IReadOnlyList<Medicamento> Anular(
        Perfil perfil,
        string solicitanteId,
        IEnumerable<Medicamento> medicamentosDeLaReceta,
        Pastillero? pastillero,
        DateTime ahora)
    {
        if (perfil is null || perfil.Id != PerfilId)
            throw new DatoInvalidoException("La receta no corresponde a este perfil.");

        bool laAnulaElProfesional = solicitanteId == ProfesionalUsuarioId;
        bool laDejaElTitular = perfil.AccesoDe(solicitanteId) == NivelDeAcceso.Total;
        if (!laAnulaElProfesional && !laDejaElTitular)
            throw new AccionNoPermitidaException("Solo el profesional que emitió la receta o quien administra el perfil la pueden anular.");

        if (EstaAnulada)
            throw new DatoInvalidoException("La receta ya está anulada.");

        var aDarDeBaja = medicamentosDeLaReceta
            .Where(medicamento => medicamento.RecetaId == Id && !medicamento.EstaDeBaja)
            .ToList();

        // El pastillero acomoda sus cajitas: la receta solo le pide que saque cada medicamento.
        foreach (var medicamento in aDarDeBaja)
        {
            pastillero?.QuitarMedicamento(medicamento);
            medicamento.DarDeBaja();
        }

        FechaHoraAnulacion = ahora;
        LaDejoElPaciente = !laAnulaElProfesional;
        return aDarDeBaja;
    }

    // Los problemas que impiden aplicarla. Los usan Revisar y Aplicar, así la regla está en un solo lugar.
    private void VerificarQueSePuedeAplicar(Pastillero? pastillero, DateOnly hoy)
    {
        if (EstaAnulada)
            throw new DatoInvalidoException("La receta está anulada: no se puede aplicar.");

        if (EstaAplicada)
            throw new DatoInvalidoException("La receta ya se aplicó. Para reponer pastillas, cargá stock en tus medicamentos.");

        if (_indicaciones.All(indicacion => indicacion.TerminoAntesDe(hoy)))
            throw new DatoInvalidoException("La receta ya terminó: todos sus medicamentos tienen fecha de fin pasada.");

        if (pastillero is null)
            throw new DatoInvalidoException("Todavía no tenés un pastillero. Creá uno antes de aplicar la receta.");

        if (pastillero.PerfilId != PerfilId)
            throw new DatoInvalidoException("El pastillero no es del perfil de la receta.");

        var partesDelPastillero = pastillero.Momentos.Select(momento => momento.Parte).ToHashSet();
        var faltantes = _indicaciones
            .SelectMany(indicacion => indicacion.Partes)
            .Distinct()
            .Where(parte => !partesDelPastillero.Contains(parte))
            .OrderBy(parte => parte)
            .ToList();

        if (faltantes.Count > 0)
            throw new DatoInvalidoException(
                $"Tu pastillero no tiene {string.Join(" ni ", faltantes.Select(NombresDeCajita.DeParte))}, que pide la receta. Agregalo antes de aplicarla.");

        // En el diario hay una sola cajita por momento, que suena todos los días: no puede respetar días específicos.
        if (pastillero.Modalidad == ModalidadPastillero.Diario && _indicaciones.Any(indicacion => indicacion.Dias.Count < 7))
            throw new DatoInvalidoException(
                "La receta indica días específicos y tu pastillero es diario: pasalo a semanal antes de aplicarla.");
    }

    // Semanal: una cajita por cada día y momento indicados. Diario: una por momento (Dia null = todos los días).
    private static IEnumerable<(DayOfWeek? Dia, ParteDelDia Parte)> CajitasDe(IndicacionDeReceta indicacion, Pastillero pastillero)
    {
        if (pastillero.Modalidad == ModalidadPastillero.Diario)
            return indicacion.Partes.Select(parte => ((DayOfWeek?)null, parte));

        return indicacion.Dias.SelectMany(dia => indicacion.Partes.Select(parte => ((DayOfWeek?)dia, parte)));
    }

    // El medicamento nace con lo que indicó el profesional; lo que solo sabe el paciente (stock, color, forma) va por defecto.
    private Medicamento CrearMedicamento(IndicacionDeReceta indicacion)
    {
        var medicamento = new Medicamento(
            PerfilId,
            indicacion.Tipo,
            indicacion.NombreMedicamento,
            indicacion.Dosis,
            ColorPorDefecto,
            FormaPorDefecto(indicacion.Tipo),
            indicacion.IntervaloHoras,
            indicacion.TomasPorJornada,
            indicacion.Dias,
            indicacion.FechaInicio,
            indicacion.FechaFin,
            stock: 0,
            umbralReposicion: 0,
            indicacion.Indicaciones);

        medicamento.AsociarAReceta(Id);
        return medicamento;
    }

    private static FormaMedicamento FormaPorDefecto(TipoMedicamento tipo) => tipo switch
    {
        TipoMedicamento.Pastilla => FormaMedicamento.Redonda,
        TipoMedicamento.Capsula => FormaMedicamento.Capsula,
        _ => FormaMedicamento.Otra
    };
}
