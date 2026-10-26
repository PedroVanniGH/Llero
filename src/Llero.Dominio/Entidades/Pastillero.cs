using System.Globalization;
using Llero.Dominio.Excepciones;
using Llero.Dominio.Reglas;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Un pastillero de cajitas: tiene de 1 a 4 momentos por día y 7 días (semanal) o 1 (diario).
/// Se arma un casillero por cada combinación de día y momento. La forma (momentos y modalidad)
/// solo se puede cambiar con el pastillero vacío; el diseño y las horas, siempre.
/// </summary>
public class Pastillero
{
    public const int MinimoMomentos = 1;
    public const int MaximoMomentos = 4;
    public const int MinimaDimension = 1;
    public const int MaximaDimension = 10;

    /// <summary>Cuántos días de tomas se pueden generar de una vez (la App pide 2 o 3).</summary>
    public const int MaximoDiasAGenerar = 7;

    private readonly List<Momento> _momentos = new();
    private readonly List<Casillero> _casilleros = new();

    public Guid Id { get; private set; }

    /// <summary>El perfil dueño del pastillero. En la v1 cada perfil tiene uno solo (lo garantiza la base).</summary>
    public Guid PerfilId { get; private set; }

    public string Nombre { get; private set; }
    public DisenoPastillero Diseno { get; private set; }
    public ModalidadPastillero Modalidad { get; private set; }
    public TipoDistribucionPastillero TipoDistribucion { get; private set; }
    public FormaPastillero Forma { get; private set; }
    public int? FilasPersonalizadas { get; private set; }
    public int? ColumnasPersonalizadas { get; private set; }
    public IReadOnlyList<Momento> Momentos => _momentos;
    public IReadOnlyList<Casillero> Casilleros => _casilleros;

    /// <summary>Indica si algún casillero tiene medicamentos cargados.</summary>
    public bool TieneMedicamentos => _casilleros.Any(c => c.Medicamentos.Count > 0);

    internal void AplicarConfiguracionValidada(Pastillero candidato)
    {
        ValidarQueNoTengaMedicamentos();
        Diseno = candidato.Diseno;
        Modalidad = candidato.Modalidad;
        TipoDistribucion = candidato.TipoDistribucion;
        Forma = candidato.Forma;
        FilasPersonalizadas = candidato.FilasPersonalizadas;
        ColumnasPersonalizadas = candidato.ColumnasPersonalizadas;
        _casilleros.Clear();
        _momentos.Clear();
        foreach (var momento in candidato.Momentos)
            _momentos.Add(new Momento(momento.Parte, momento.HoraConfigurada, Id));
        OrdenarMomentos();
        ArmarCasilleros();
        foreach (var casillero in candidato.Casilleros)
            foreach (var medicamento in casillero.Medicamentos)
                AgregarMedicamento(casillero.Dia, casillero.Momento.Parte, medicamento);
    }

    /// <param name="horas">
    /// La hora de cada parte del día que tiene el pastillero. Es un diccionario porque no admite
    /// claves repetidas: no se puede pasar dos veces la misma parte del día.
    /// </param>
    public Pastillero(Guid perfilId, string nombre, DisenoPastillero diseno, ModalidadPastillero modalidad, IReadOnlyDictionary<ParteDelDia, TimeOnly> horas)
    {
        if (perfilId == Guid.Empty)
            throw new DatoInvalidoException("El pastillero tiene que pertenecer a un perfil.");

        if (string.IsNullOrWhiteSpace(nombre))
            throw new DatoInvalidoException("El nombre del pastillero es obligatorio.");

        if (horas is null)
            throw new DatoInvalidoException($"El pastillero tiene que tener entre {MinimoMomentos} y {MaximoMomentos} momentos por día.");

        ValidarCantidadDeMomentos(horas.Count);

        Id = Guid.NewGuid();
        PerfilId = perfilId;
        Nombre = nombre.Trim();
        Diseno = diseno;
        Modalidad = modalidad;
        TipoDistribucion = TipoDistribucionPastillero.Generada;
        Forma = FormaPastillero.Rectangular;

        // El pastillero crea sus propios momentos: así nadie de afuera comparte el objeto
        // y cambiar la hora de este pastillero no puede afectar a otro.
        foreach (var (parte, hora) in horas)
        {
            _momentos.Add(new Momento(parte, hora, Id));
        }

        OrdenarMomentos();
        ArmarCasilleros();
    }

    private Pastillero()
    {
        Nombre = null!;
    }

    /// <summary>
    /// Cambia el diseño. Se permite aunque haya medicamentos: solo cambia cómo se dibuja.
    /// </summary>
    public void CambiarDiseno(DisenoPastillero nuevoDiseno)
    {
        Diseno = nuevoDiseno;
    }

    /// <summary>
    /// Describe un pastillero físico mediante una grilla. Llero interpreta si los días entran mejor
    /// en filas, en columnas o si tiene que recorrer los casilleros de manera secuencial.
    /// Se puede cambiar con medicamentos porque no altera los días, horarios ni tomas.
    /// </summary>
    public void PersonalizarDistribucion(FormaPastillero forma, int filas, int columnas)
    {
        if (!Enum.IsDefined(forma))
            throw new DatoInvalidoException("La forma del pastillero no es válida.");

        ValidarDimension(filas, "filas");
        ValidarDimension(columnas, "columnas");

        if (forma == FormaPastillero.Cuadrada && filas != columnas)
            throw new DatoInvalidoException("Un pastillero cuadrado tiene que tener la misma cantidad de filas y columnas.");

        if (filas * columnas < _casilleros.Count)
            throw new DatoInvalidoException(
                $"La distribución necesita al menos {_casilleros.Count} lugares para todos los casilleros.");

        TipoDistribucion = TipoDistribucionPastillero.Personalizada;
        Forma = forma;
        FilasPersonalizadas = filas;
        ColumnasPersonalizadas = columnas;
    }

    /// <summary>Descarta la descripción física y vuelve a la grilla que Llero calcula automáticamente.</summary>
    public void UsarDistribucionGenerada()
    {
        TipoDistribucion = TipoDistribucionPastillero.Generada;
        Forma = FormaPastillero.Rectangular;
        FilasPersonalizadas = null;
        ColumnasPersonalizadas = null;
    }

    /// <summary>
    /// Interpreta la configuración actual y devuelve la posición de cada casillero.
    /// Las posiciones empiezan en cero para que puedan usarse directamente en una grilla de UI.
    /// </summary>
    public DistribucionPastillero ObtenerDistribucion()
    {
        int filas;
        int columnas;

        if (TipoDistribucion == TipoDistribucionPastillero.Personalizada)
        {
            if (FilasPersonalizadas is null || ColumnasPersonalizadas is null)
                throw new DatoInvalidoException("La distribución personalizada está incompleta.");

            filas = FilasPersonalizadas.Value;
            columnas = ColumnasPersonalizadas.Value;
        }
        else
        {
            filas = Modalidad == ModalidadPastillero.Semanal ? _momentos.Count : 1;
            columnas = Modalidad == ModalidadPastillero.Semanal ? 7 : _momentos.Count;
        }

        var acomodo = InterpretarAcomodo(filas, columnas);
        var posiciones = PosicionarCasilleros(acomodo, columnas);
        return new DistribucionPastillero(TipoDistribucion, Forma, acomodo, filas, columnas, posiciones);
    }

    /// <summary>
    /// Cambia la hora de un momento. Se permite aunque haya medicamentos: la grilla no cambia.
    /// Todos los casilleros de ese momento apuntan al mismo objeto, así que el cambio vale para todos los días.
    /// </summary>
    /// <exception cref="DatoInvalidoException">Si el pastillero no tiene ese momento.</exception>
    public void CambiarHora(ParteDelDia parte, TimeOnly nuevaHora)
    {
        var momento = _momentos.FirstOrDefault(m => m.Parte == parte)
            ?? throw new DatoInvalidoException("El pastillero no tiene ese momento del día.");

        momento.CambiarHora(nuevaHora);
    }

    /// <summary>
    /// Agrega un momento del día y vuelve a armar los casilleros.
    /// </summary>
    /// <exception cref="DatoInvalidoException">Si el momento está repetido o se supera el máximo.</exception>
    /// <exception cref="PastilleroConMedicamentosException">Si hay medicamentos cargados.</exception>
    public void AgregarMomento(ParteDelDia parte, TimeOnly hora)
    {
        // Primero se valida todo y recién después se modifica: si algo falla, el pastillero queda como estaba.
        if (_momentos.Any(m => m.Parte == parte))
            throw new DatoInvalidoException("No se puede repetir un momento del día en el mismo pastillero.");

        ValidarCantidadDeMomentos(_momentos.Count + 1);
        ValidarCapacidadPersonalizada(CantidadDeCasilleros(Modalidad, _momentos.Count + 1));
        ValidarQueNoTengaMedicamentos();

        _momentos.Add(new Momento(parte, hora, Id));
        OrdenarMomentos();
        ArmarCasilleros();
    }

    /// <summary>
    /// Quita un momento del día y vuelve a armar los casilleros.
    /// </summary>
    /// <exception cref="DatoInvalidoException">Si el momento no existe o es el único.</exception>
    /// <exception cref="PastilleroConMedicamentosException">Si hay medicamentos cargados.</exception>
    public void QuitarMomento(ParteDelDia parte)
    {
        var momento = _momentos.FirstOrDefault(m => m.Parte == parte)
            ?? throw new DatoInvalidoException("El pastillero no tiene ese momento del día.");

        ValidarCantidadDeMomentos(_momentos.Count - 1);
        ValidarQueNoTengaMedicamentos();

        _momentos.Remove(momento);
        ArmarCasilleros();
    }

    /// <summary>
    /// Cambia entre semanal y diario y vuelve a armar los casilleros.
    /// Si la modalidad es la misma no hace nada.
    /// </summary>
    /// <exception cref="PastilleroConMedicamentosException">Si hay medicamentos cargados.</exception>
    public void CambiarModalidad(ModalidadPastillero nuevaModalidad)
    {
        if (nuevaModalidad == Modalidad)
            return;

        ValidarCapacidadPersonalizada(CantidadDeCasilleros(nuevaModalidad, _momentos.Count));
        ValidarQueNoTengaMedicamentos();

        Modalidad = nuevaModalidad;
        ArmarCasilleros();
    }

    /// <summary>
    /// Saca el medicamento de todas las cajitas donde esté (por ejemplo, al anular la receta que lo indicó).
    /// Si no está en ninguna, no hace nada.
    /// </summary>
    public void QuitarMedicamento(Medicamento medicamento)
    {
        if (medicamento is null)
            throw new DatoInvalidoException("No se puede quitar un medicamento vacío del pastillero.");

        foreach (var casillero in _casilleros)
        {
            // Se busca por Id: la instancia de la cajita puede no ser la misma que la recibida.
            var enLaCajita = casillero.Medicamentos.FirstOrDefault(m => m.Id == medicamento.Id);
            if (enLaCajita is not null)
                casillero.QuitarMedicamento(enLaCajita);
        }
    }

    /// <summary>
    /// Carga un medicamento en la cajita de ese día y momento.
    /// Un medicamento cada X horas va en una sola cajita por día: si estuviera en dos, se armarían
    /// dos jornadas superpuestas. Los de hora fija sí pueden repetirse (por ejemplo, mañana y noche).
    /// </summary>
    /// <param name="dia">Día de la cajita; null en el pastillero diario.</param>
    /// <exception cref="DatoInvalidoException">
    /// Si no existe esa cajita, si el medicamento ya está en ella o si es cada X horas y ya está en otra cajita del mismo día.
    /// </exception>
    public void AgregarMedicamento(DayOfWeek? dia, ParteDelDia parte, Medicamento medicamento)
    {
        if (medicamento is null)
            throw new DatoInvalidoException("No se puede agregar un medicamento vacío al pastillero.");

        medicamento.VerificarQueEsteActivo();

        var casillero = _casilleros.FirstOrDefault(c => c.Dia == dia && c.Momento.Parte == parte)
            ?? throw new DatoInvalidoException("El pastillero no tiene esa cajita.");

        if (medicamento.EsCadaXHoras)
        {
            // La cajita donde ya está es la primera toma del día; desde ahí Llero arma el resto de la serie.
            var dondeYaEsta = _casilleros.FirstOrDefault(c => c.Dia == dia && c != casillero
                && c.Medicamentos.Any(m => m.Id == medicamento.Id));
            if (dondeYaEsta is not null)
                throw new DatoInvalidoException(MensajeCadaXHorasYaUbicado(medicamento, dondeYaEsta));
        }

        casillero.AgregarMedicamento(medicamento);
    }

    /// <summary>
    /// Devuelve las tomas de esa fecha para los medicamentos vigentes en los casilleros de ese día
    /// (en el diario, todos los casilleros). La fecha es la jornada de las tomas.
    /// Hora fija: una toma a la hora del momento. Cada X horas: la serie de la jornada, empezando a la
    /// hora del momento y separada por el intervalo; las que pasan de medianoche siguen siendo de esta jornada.
    /// Las tomas no se guardan en el pastillero: quien llama decide qué hacer con ellas.
    /// </summary>
    /// <param name="ultimaTomaPorMedicamento">
    /// Para cada medicamento, la hora de referencia de su última toma anterior a esta jornada
    /// (<see cref="Toma.HoraDeReferencia"/>, en UTC). En los cada X horas, la serie no empieza antes de
    /// esa hora más el intervalo (ver <see cref="HorarioCadaXHoras.PrimeraTomaDeLaJornada"/>).
    /// Si un medicamento no está, o no se pasa el diccionario, empieza a la hora configurada.
    /// </param>
    public IReadOnlyList<Toma> GenerarTomas(DateOnly fecha, IReadOnlyDictionary<Guid, DateTime>? ultimaTomaPorMedicamento = null)
    {
        var tomas = new List<Toma>();

        foreach (var casillero in _casilleros)
        {
            // Dia null es el pastillero diario: sus casilleros valen para cualquier fecha.
            if (!(casillero.Dia == fecha.DayOfWeek || casillero.Dia == null))
                continue;

            var horaConfigurada = HoraArgentina.AUtc(fecha, casillero.Momento.HoraConfigurada);

            foreach (var medicamento in casillero.Medicamentos)
            {
                // La vigencia se mira con la fecha de la jornada, no con la del reloj.
                if (!medicamento.EstaVigenteEl(fecha))
                    continue;

                // Hora fija: TomasPorJornada e IntervaloHoras son null → una sola toma.
                int cantidad = medicamento.TomasPorJornada ?? 1;
                int intervalo = medicamento.IntervaloHoras ?? 0;

                // TryGetValue devuelve false si el medicamento no está en el diccionario.
                var primeraToma = horaConfigurada;
                if (medicamento.EsCadaXHoras && ultimaTomaPorMedicamento is not null
                    && ultimaTomaPorMedicamento.TryGetValue(medicamento.Id, out var ultimaToma))
                {
                    primeraToma = HorarioCadaXHoras.PrimeraTomaDeLaJornada(horaConfigurada, ultimaToma, intervalo);
                }

                for (int numero = 1; numero <= cantidad; numero++)
                {
                    var fechaHora = primeraToma.AddHours(intervalo * (numero - 1));
                    tomas.Add(new Toma(medicamento, fechaHora, fecha, casillero.Momento.Parte, numero));
                }
            }
        }

        return tomas;
    }

    /// <summary>
    /// Devuelve las tomas del rango de jornadas (desde y hasta incluidos) que todavía no están guardadas.
    /// Genera día por día: la última toma de cada medicamento (guardada o recién generada) se usa para
    /// calcular la primera del día siguiente, así un atraso en un cada X horas se arrastra por todo el rango.
    /// </summary>
    /// <param name="existentes">
    /// Las tomas ya guardadas de los medicamentos del pastillero. Para calcular bien la primera jornada,
    /// tienen que incluir las de los dos días anteriores a <paramref name="desde"/>.
    /// </param>
    /// <exception cref="DatoInvalidoException">Si el rango está al revés o supera <see cref="MaximoDiasAGenerar"/> días.</exception>
    public IReadOnlyList<Toma> GenerarTomasFaltantes(DateOnly desde, DateOnly hasta, IEnumerable<Toma> existentes)
    {
        if (hasta < desde)
            throw new DatoInvalidoException("La fecha de fin no puede ser anterior a la de inicio.");

        if (hasta.DayNumber - desde.DayNumber + 1 > MaximoDiasAGenerar)
            throw new DatoInvalidoException($"Se pueden pedir como máximo {MaximoDiasAGenerar} días de tomas.");

        if (existentes is null)
            throw new DatoInvalidoException("Faltan las tomas guardadas.");

        // Diccionario por la identidad natural de la toma (la misma del índice único de la base).
        // La clave es una tupla: dos tuplas con los mismos valores son iguales.
        var guardadas = existentes.ToDictionary(t => (t.MedicamentoId, t.Jornada, t.ParteDelDia, t.NumeroDeToma));

        // Última toma de cada medicamento antes del rango.
        var ultimas = new Dictionary<Guid, Toma>();
        foreach (var toma in guardadas.Values.Where(t => t.Jornada < desde))
            RecordarSiEsPosterior(ultimas, toma);

        var nuevas = new List<Toma>();

        for (var fecha = desde; fecha <= hasta; fecha = fecha.AddDays(1))
        {
            var horasDeReferencia = ultimas.ToDictionary(par => par.Key, par => par.Value.HoraDeReferencia);

            foreach (var generada in GenerarTomas(fecha, horasDeReferencia))
            {
                // Si ya estaba guardada se usa la guardada: puede tener respuesta o haber sido reacomodada.
                if (!guardadas.TryGetValue((generada.MedicamentoId, generada.Jornada, generada.ParteDelDia, generada.NumeroDeToma), out var toma))
                {
                    toma = generada;
                    nuevas.Add(generada);
                }

                RecordarSiEsPosterior(ultimas, toma);
            }
        }

        return nuevas;
    }

    /// <summary>
    /// Hora en que debería sonar la toma según la configuración del pastillero, sin atrasos:
    /// la hora del momento de su jornada más un intervalo por cada toma anterior de la serie. En UTC.
    /// </summary>
    /// <exception cref="DatoInvalidoException">Si el pastillero no tiene el momento de la toma.</exception>
    public DateTime HoraConfiguradaDe(Toma toma)
    {
        if (toma is null)
            throw new DatoInvalidoException("Falta la toma.");

        var momento = _momentos.FirstOrDefault(m => m.Parte == toma.ParteDelDia)
            ?? throw new DatoInvalidoException("El pastillero no tiene ese momento del día.");

        int intervalo = toma.Medicamento.IntervaloHoras ?? 0;
        return HoraArgentina.AUtc(toma.Jornada, momento.HoraConfigurada).AddHours(intervalo * (toma.NumeroDeToma - 1));
    }

    // "Amoxicilina ya está en la cajita del lunes a la mañana. Como se toma cada 8 horas, desde ahí Llero arma
    // solas las tomas de las 06:00, 14:00 y 22:00: no hace falta ponerla en otra cajita del mismo día."
    private static string MensajeCadaXHorasYaUbicado(Medicamento medicamento, Casillero dondeYaEsta)
    {
        var horas = HorarioCadaXHoras.HorasDeLaJornada(
                dondeYaEsta.Momento.HoraConfigurada, medicamento.IntervaloHoras!.Value, medicamento.TomasPorJornada ?? 1)
            .Select(h => h.ToString("HH:mm", CultureInfo.InvariantCulture))
            .ToList();
        string yaEsta = $"{medicamento.Nombre} ya está en la cajita {NombresDeCajita.DeCajita(dondeYaEsta.Dia, dondeYaEsta.Momento.Parte)}.";

        // Con una sola toma por jornada no hay serie que armar: se explica eso, que es lo que el usuario configuró.
        if (horas.Count == 1)
            return $"{yaEsta} Está configurada para tomarse 1 vez por día, a las {horas[0]}. "
                + "Si la tomás más veces, cambiá \"Veces por día\" en el medicamento.";

        string listado = $"{string.Join(", ", horas.Take(horas.Count - 1))} y {horas[^1]}";
        return $"{yaEsta} Como se toma cada {medicamento.IntervaloHoras} horas, desde ahí Llero arma solas las tomas de las {listado}: "
            + "no hace falta ponerla en otra cajita del mismo día.";
    }

    // Regla de la cantidad de momentos: de 1 a 4. Recibe la cantidad que quedaría después del cambio.
    // La usan el constructor y los métodos que cambian la forma, así la regla está en un solo lugar.
    private static void ValidarCantidadDeMomentos(int cantidad)
    {
        if (cantidad < MinimoMomentos || cantidad > MaximoMomentos)
            throw new DatoInvalidoException($"El pastillero tiene que tener entre {MinimoMomentos} y {MaximoMomentos} momentos por día.");
    }

    private static void ValidarDimension(int valor, string nombre)
    {
        if (valor < MinimaDimension || valor > MaximaDimension)
            throw new DatoInvalidoException(
                $"La cantidad de {nombre} tiene que estar entre {MinimaDimension} y {MaximaDimension}.");
    }

    private void ValidarCapacidadPersonalizada(int casillerosNecesarios)
    {
        if (TipoDistribucion == TipoDistribucionPastillero.Personalizada
            && FilasPersonalizadas!.Value * ColumnasPersonalizadas!.Value < casillerosNecesarios)
        {
            throw new DatoInvalidoException(
                $"La distribución personalizada no tiene lugar para {casillerosNecesarios} casilleros.");
        }
    }

    private static int CantidadDeCasilleros(ModalidadPastillero modalidad, int momentos) =>
        modalidad == ModalidadPastillero.Semanal ? 7 * momentos : momentos;

    private AcomodoPastillero InterpretarAcomodo(int filas, int columnas)
    {
        if (Modalidad == ModalidadPastillero.Semanal)
        {
            if (columnas >= 7 && filas >= _momentos.Count)
                return AcomodoPastillero.DiasEnColumnas;

            if (filas >= 7 && columnas >= _momentos.Count)
                return AcomodoPastillero.DiasEnFilas;
        }

        return AcomodoPastillero.Secuencial;
    }

    private IReadOnlyList<PosicionCasillero> PosicionarCasilleros(AcomodoPastillero acomodo, int columnas)
    {
        // Los momentos van en el orden del día (mañana, mediodía, tarde, noche) y no en el orden en que se
        // agregaron, que es el que trae la base. Se busca por MomentoId y no por casillero.Momento: la API lee
        // los pastilleros con AsNoTracking y EF no completa esa navegación.
        var momentosEnOrden = _momentos.OrderBy(momento => momento.Parte).ToList();
        int OrdenDelMomento(Casillero casillero) =>
            momentosEnOrden.FindIndex(momento => momento.Id == casillero.MomentoId);

        if (acomodo == AcomodoPastillero.DiasEnColumnas)
        {
            return _casilleros.Select(casillero => new PosicionCasillero(
                casillero.Id,
                OrdenDelMomento(casillero),
                OrdenDelDia(casillero.Dia))).ToList();
        }

        if (acomodo == AcomodoPastillero.DiasEnFilas)
        {
            return _casilleros.Select(casillero => new PosicionCasillero(
                casillero.Id,
                OrdenDelDia(casillero.Dia),
                OrdenDelMomento(casillero))).ToList();
        }

        return _casilleros
            .OrderBy(casillero => OrdenDelDia(casillero.Dia))
            .ThenBy(OrdenDelMomento)
            .Select((casillero, indice) =>
                new PosicionCasillero(casillero.Id, indice / columnas, indice % columnas))
            .ToList();
    }

    private static int OrdenDelDia(DayOfWeek? dia) => dia switch
    {
        null => 0,
        DayOfWeek.Monday => 0,
        DayOfWeek.Tuesday => 1,
        DayOfWeek.Wednesday => 2,
        DayOfWeek.Thursday => 3,
        DayOfWeek.Friday => 4,
        DayOfWeek.Saturday => 5,
        DayOfWeek.Sunday => 6,
        _ => throw new DatoInvalidoException("El casillero tiene un día inválido.")
    };

    // Guarda la toma como la última de su medicamento si viene después de la que había.
    // Las tuplas (jornada, número) se comparan elemento por elemento: primero la jornada y, si empatan, el número.
    private static void RecordarSiEsPosterior(Dictionary<Guid, Toma> ultimas, Toma toma)
    {
        if (!ultimas.TryGetValue(toma.MedicamentoId, out var actual)
            || (toma.Jornada, toma.NumeroDeToma).CompareTo((actual.Jornada, actual.NumeroDeToma)) > 0)
        {
            ultimas[toma.MedicamentoId] = toma;
        }
    }

    private void ValidarQueNoTengaMedicamentos()
    {
        if (TieneMedicamentos)
            throw new PastilleroConMedicamentosException();
    }

    // Deja los momentos ordenados de la mañana a la noche (el orden del enum ParteDelDia).
    private void OrdenarMomentos()
    {
        _momentos.Sort((a, b) => a.Parte.CompareTo(b.Parte));
    }

    // Crea un casillero por cada día y momento. En el diario hay un solo "día" (null = todos los días).
    // Antes descarta los casilleros anteriores, porque se llama cada vez que cambia la forma.
    private void ArmarCasilleros()
    {
        _casilleros.Clear();

        IEnumerable<DayOfWeek?> dias = Modalidad == ModalidadPastillero.Semanal
            ? Enum.GetValues<DayOfWeek>().Select(d => (DayOfWeek?)d)
            : new DayOfWeek?[] { null };

        foreach (var dia in dias)
        {
            foreach (var momento in _momentos)
            {
                _casilleros.Add(new Casillero(momento, dia));
            }
        }
    }
}
