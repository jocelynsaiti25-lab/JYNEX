using EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;
using EtbotFarma.Domain.Entities;
using FluentValidation;

namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Validators;

public sealed class EliminarMedicamentoValidator : AbstractValidator<EliminarMedicamentoCommand>
{
    public const string MensajeMedicamentoNoExiste = "El medicamento no existe";

    public EliminarMedicamentoValidator()
    {
        RuleFor(command => command.IdMedicamento)
            .GreaterThan(0).WithMessage(MensajeMedicamentoNoExiste);

        RuleFor(command => command.Motivo)
            .Must(motivo => !string.IsNullOrWhiteSpace(motivo)).WithMessage(EliminarLoteValidator.MensajeMotivoObligatorio)
            .Must(motivo => (motivo?.Trim().Length ?? 0) <= Movimiento.LongitudMaximaMotivo).WithMessage(EliminarLoteValidator.MensajeMotivoLargo);
    }
}
