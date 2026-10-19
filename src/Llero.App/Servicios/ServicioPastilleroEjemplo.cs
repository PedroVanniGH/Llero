using Llero.Dominio.Entidades;

namespace Llero.App.Servicios;

/// <summary>
/// Datos de ejemplo para ver el pastillero mientras no existan los endpoints del Tema 1.
/// Los nombres son genéricos a propósito ("Medicamento de ejemplo"), no son medicamentos reales.
/// Se arman con las clases del dominio, así las validaciones son las mismas que tendrán los datos reales.
/// </summary>
public class ServicioPastilleroEjemplo : IServicioPastillero
{
    // Perfil inventado: todos los datos de ejemplo pertenecen al mismo paciente.
    private static readonly Guid PerfilDeEjemplo = Guid.NewGuid();

    public bool UsaDatosDeEjemplo => true;

    public Task<IReadOnlyList<Pastillero>> ObtenerPastillerosAsync()
    {
        var horas = new Dictionary<ParteDelDia, TimeOnly>
        {
            [ParteDelDia.Manana] = new TimeOnly(8, 0),
            [ParteDelDia.Mediodia] = new TimeOnly(13, 0),
            [ParteDelDia.Noche] = new TimeOnly(21, 0)
        };

        var pastillero = new Pastillero(PerfilDeEjemplo, "Pastillero de ejemplo", DisenoPastillero.RectangularIconos, ModalidadPastillero.Semanal, horas);

        var todosLosDias = Enum.GetValues<DayOfWeek>();
        var ejemplo1 = CrearMedicamento("Medicamento de ejemplo 1", "#F4F2EE", FormaMedicamento.Redonda, todosLosDias, stock: 20);
        var ejemplo2 = CrearMedicamento("Medicamento de ejemplo 2", "#C93A33", FormaMedicamento.Capsula, todosLosDias, stock: 3);
        var ejemplo3 = CrearMedicamento("Medicamento de ejemplo 3", "#D99A2B", FormaMedicamento.Ovalada,
            new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday }, stock: 12);

        foreach (var casillero in pastillero.Casilleros)
        {
            if (casillero.Momento.Parte == ParteDelDia.Manana)
                pastillero.AgregarMedicamento(casillero.Dia, casillero.Momento.Parte, ejemplo1);

            if (casillero.Momento.Parte == ParteDelDia.Noche)
                pastillero.AgregarMedicamento(casillero.Dia, casillero.Momento.Parte, ejemplo2);

            if (casillero.Momento.Parte == ParteDelDia.Mediodia && casillero.Dia is { } dia && ejemplo3.DiasDeLaSemana.Contains(dia))
                pastillero.AgregarMedicamento(casillero.Dia, casillero.Momento.Parte, ejemplo3);
        }

        return Task.FromResult<IReadOnlyList<Pastillero>>(new[] { pastillero });
    }

    private static Medicamento CrearMedicamento(string nombre, string color, FormaMedicamento forma, IEnumerable<DayOfWeek> dias, int stock)
    {
        return new Medicamento(
            PerfilDeEjemplo,
            TipoMedicamento.Pastilla,
            nombre,
            dosis: "1 unidad",
            color,
            forma,
            intervaloHoras: null,
            tomasPorJornada: null,
            dias,
            fechaInicio: DateOnly.FromDateTime(DateTime.Today),
            fechaFin: null,
            stock,
            umbralReposicion: 5,
            indicaciones: "Dato de ejemplo.");
    }
}
