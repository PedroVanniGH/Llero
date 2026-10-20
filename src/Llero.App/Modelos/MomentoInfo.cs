using Llero.Dominio.Entidades;

namespace Llero.App.Modelos;

public record MomentoInfo(Guid Id, ParteDelDia Parte, TimeOnly HoraConfigurada);
