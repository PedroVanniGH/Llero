using Llero.Dominio.Excepciones;

namespace Llero.Dominio.Entidades;

/// <summary>
/// Una persona que toma medicamentos. Puede ser el perfil propio de una cuenta con rol Paciente
/// o un perfil a cargo (por ejemplo, un hijo) sin cuenta, que maneja por completo su titular.
/// Los vínculos con cuidadores y profesionales se crean y se borran solo a través del perfil.
/// </summary>
public class Perfil
{
    private readonly List<Vinculo> _vinculos = new();

    public Guid Id { get; private set; }
    public string Nombre { get; private set; }

    /// <summary>
    /// Id de la cuenta que administra el perfil (el Id de Identity, que es un string).
    /// En un perfil propio es la cuenta de la misma persona; en uno a cargo, la de quien lo creó.
    /// </summary>
    public string TitularUsuarioId { get; private set; }

    /// <summary>true si es un perfil sin cuenta propia, manejado por el titular.</summary>
    public bool EsACargo { get; private set; }

    public IReadOnlyList<Vinculo> Vinculos => _vinculos;

    // Privado: para crear un perfil se usan CrearPropio o CrearACargo, que dicen qué tipo de perfil es.
    private Perfil(string titularUsuarioId, string nombre, bool esACargo)
    {
        if (string.IsNullOrWhiteSpace(titularUsuarioId))
            throw new DatoInvalidoException("El perfil tiene que pertenecer a una cuenta.");

        Id = Guid.NewGuid();
        Nombre = ValidarNombre(nombre);
        TitularUsuarioId = titularUsuarioId;
        EsACargo = esACargo;
    }

    private Perfil()
    {
        Nombre = null!;
        TitularUsuarioId = null!;
    }

    /// <summary>Crea el perfil de la persona dueña de la cuenta (rol Paciente).</summary>
    /// <exception cref="DatoInvalidoException">Si falta la cuenta o el nombre.</exception>
    public static Perfil CrearPropio(string usuarioId, string nombre)
    {
        return new Perfil(usuarioId, nombre, esACargo: false);
    }

    /// <summary>Crea un perfil sin cuenta propia que maneja el titular (por ejemplo, un hijo).</summary>
    /// <exception cref="DatoInvalidoException">Si falta la cuenta del titular o el nombre.</exception>
    public static Perfil CrearACargo(string titularUsuarioId, string nombre)
    {
        return new Perfil(titularUsuarioId, nombre, esACargo: true);
    }

    /// <summary>
    /// Regla única para administrar el perfil (renombrarlo, invitar, ver sus vínculos o borrarlo):
    /// solo puede el titular. La usan los métodos de esta clase y la API.
    /// </summary>
    /// <exception cref="AccionNoPermitidaException">Si quien lo pide no es el titular.</exception>
    public void VerificarQueEsTitular(string solicitanteId)
    {
        if (solicitanteId != TitularUsuarioId)
            throw new AccionNoPermitidaException("Solo quien administra este perfil puede hacer esto.");
    }

    /// <exception cref="AccionNoPermitidaException">Si quien lo pide no es el titular.</exception>
    /// <exception cref="DatoInvalidoException">Si el nombre está vacío.</exception>
    public void CambiarNombre(string solicitanteId, string nuevoNombre)
    {
        VerificarQueEsTitular(solicitanteId);
        Nombre = ValidarNombre(nuevoNombre);
    }

    /// <summary>Genera un código para que otra persona se vincule a este perfil con el tipo indicado.</summary>
    /// <exception cref="AccionNoPermitidaException">Si quien lo pide no es el titular.</exception>
    public CodigoInvitacion GenerarCodigo(string solicitanteId, TipoVinculo tipo, DateTime ahora)
    {
        VerificarQueEsTitular(solicitanteId);
        return CodigoInvitacion.Generar(Id, tipo, ahora);
    }

    /// <summary>
    /// Controla que el perfil se pueda borrar: solo un perfil a cargo y solo su titular.
    /// El perfil propio no se borra porque es el de la cuenta (borrar la cuenta queda para más adelante).
    /// </summary>
    /// <exception cref="AccionNoPermitidaException">Si quien lo pide no es el titular.</exception>
    /// <exception cref="DatoInvalidoException">Si es el perfil propio.</exception>
    public void VerificarQueSePuedeBorrar(string solicitanteId)
    {
        VerificarQueEsTitular(solicitanteId);

        if (!EsACargo)
            throw new DatoInvalidoException("Tu perfil propio no se puede borrar: es el de tu cuenta.");
    }

    /// <summary>
    /// Vincula a la cuenta que ingresó el código, con el tipo que indica el código, y lo marca como usado.
    /// </summary>
    /// <param name="tiposHabilitados">
    /// Los tipos de vínculo que permiten los roles de la cuenta (por ejemplo, [Cuidador] si tiene ese rol).
    /// Los arma la API a partir de Identity: el dominio no consulta roles, los recibe como dato.
    /// </param>
    /// <returns>El vínculo creado.</returns>
    /// <exception cref="DatoInvalidoException">Si el código es de otro perfil o el titular intenta vincularse a su propio perfil.</exception>
    /// <exception cref="RolRequeridoException">Si la cuenta no tiene el rol que pide el código.</exception>
    /// <exception cref="VinculoDuplicadoException">Si la cuenta ya está vinculada a este perfil.</exception>
    /// <exception cref="CodigoYaUsadoException">Si el código ya se usó.</exception>
    /// <exception cref="CodigoVencidoException">Si el código venció.</exception>
    public Vinculo AceptarInvitacion(
        CodigoInvitacion codigo,
        string usuarioId,
        IReadOnlyCollection<TipoVinculo> tiposHabilitados,
        DateTime ahora)
    {
        // Primero se valida todo y recién después se modifica: si algo falla,
        // el código sigue sin usar y el perfil queda como estaba.
        if (codigo is null)
            throw new DatoInvalidoException("Falta el código de invitación.");

        if (codigo.PerfilId != Id)
            throw new DatoInvalidoException("Este código de invitación no corresponde a este perfil.");

        if (string.IsNullOrWhiteSpace(usuarioId))
            throw new DatoInvalidoException("El vínculo tiene que estar asociado a una cuenta.");

        if (usuarioId == TitularUsuarioId)
            throw new DatoInvalidoException("No podés vincularte a un perfil que ya administrás.");

        if (tiposHabilitados is null || !tiposHabilitados.Contains(codigo.Tipo))
            throw new RolRequeridoException(codigo.Tipo);

        if (_vinculos.Any(vinculo => vinculo.UsuarioId == usuarioId))
            throw new VinculoDuplicadoException();

        // Usar valida vigencia y uso previo antes de marcarlo: si lanza, nada cambió.
        codigo.Usar(ahora);

        var nuevoVinculo = new Vinculo(Id, usuarioId, codigo.Tipo, ahora);
        _vinculos.Add(nuevoVinculo);

        return nuevoVinculo;
    }

    /// <summary>
    /// Quita el vínculo de una cuenta. Lo puede pedir el titular (quita a cualquiera)
    /// o la persona vinculada (se quita a sí misma).
    /// </summary>
    /// <param name="solicitanteId">La cuenta que pide desvincular (la que inició sesión).</param>
    /// <param name="usuarioIdADesvincular">La cuenta cuyo vínculo se quita.</param>
    /// <exception cref="AccionNoPermitidaException">Si quien lo pide no es el titular ni la persona vinculada.</exception>
    /// <exception cref="DatoInvalidoException">Si esa cuenta no está vinculada a este perfil.</exception>
    public void Desvincular(string solicitanteId, string usuarioIdADesvincular)
    {
        bool esTitular = solicitanteId == TitularUsuarioId;
        bool esElVinculado = solicitanteId == usuarioIdADesvincular;

        if (!esTitular && !esElVinculado)
            throw new AccionNoPermitidaException("Solo el titular del perfil o la persona vinculada pueden quitar este vínculo.");

        var vinculo = _vinculos.FirstOrDefault(v => v.UsuarioId == usuarioIdADesvincular)
            ?? throw new DatoInvalidoException("Esa persona no está vinculada a este perfil.");

        _vinculos.Remove(vinculo);
    }

    /// <summary>
    /// Indica qué puede hacer la cuenta en este perfil. La usan la API para autorizar cada pedido
    /// y la App para mostrar u ocultar botones, así la regla está en un solo lugar.
    /// </summary>
    public NivelDeAcceso AccesoDe(string usuarioId)
    {
        if (usuarioId == TitularUsuarioId)
            return NivelDeAcceso.Total;

        var vinculo = _vinculos.FirstOrDefault(v => v.UsuarioId == usuarioId);

        // Si no está vinculado, vinculo es null y "vinculo?.Tipo" también: cae en "_".
        return vinculo?.Tipo switch
        {
            TipoVinculo.Profesional => NivelDeAcceso.Tratamientos,
            TipoVinculo.Cuidador => NivelDeAcceso.Lectura,
            _ => NivelDeAcceso.Ninguno
        };
    }

    // Regla del nombre en un solo lugar: la usan el constructor y CambiarNombre.
    private static string ValidarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DatoInvalidoException("El nombre del perfil es obligatorio.");

        return nombre.Trim();
    }
}
