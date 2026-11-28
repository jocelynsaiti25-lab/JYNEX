using EtbotFarma.Application.EliminacionMedicamentosLotes.Queries;
using FluentValidation;

namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Validators;

public sealed class ConsultarResumenEliminacionMedicamentoValidator
    : AbstractValidator<ConsultarResumenEliminacionMedicamentoQuery>
{
    public ConsultarResumenEliminacionMedicamentoValidator()
    {
        RuleFor(query => query.IdMedicamento)
            .GreaterThan(0).WithMessage(EliminarMedicamentoValidator.MensajeMedicamentoNoExiste);
    }
}
