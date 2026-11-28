using EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;
using EtbotFarma.Domain.Entities;
using FluentValidation;

namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Validators;

public sealed class EliminarLoteValidator : AbstractValidator<EliminarLoteCommand>
{
    public const string MensajeLoteNoExiste = "El lote no existe";
    public const string MensajeMotivoObligatorio = "El motivo es obligatorio.";
    public const string MensajeMotivoLargo = "El motivo no puede tener más de 200 caracteres.";

    public EliminarLoteValidator()
    {
        RuleFor(command => command.IdLote)
            .GreaterThan(0).WithMessage(MensajeLoteNoExiste);

        RuleFor(command => command.Motivo)
            .Must(motivo => !string.IsNullOrWhiteSpace(motivo)).WithMessage(MensajeMotivoObligatorio)
            .Must(motivo => (motivo?.Trim().Length ?? 0) <= Movimiento.LongitudMaximaMotivo).WithMessage(MensajeMotivoLargo);
    }
}
