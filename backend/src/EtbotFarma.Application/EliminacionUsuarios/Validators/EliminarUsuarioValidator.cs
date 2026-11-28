using EtbotFarma.Application.EliminacionUsuarios.Commands;
using FluentValidation;

namespace EtbotFarma.Application.EliminacionUsuarios.Validators;

public sealed class EliminarUsuarioValidator : AbstractValidator<EliminarUsuarioCommand>
{
    public const string MensajeUsuarioNoExiste = "El usuario no existe";

    public EliminarUsuarioValidator()
    {
        RuleFor(command => command.IdUsuario)
            .GreaterThan(0).WithMessage(MensajeUsuarioNoExiste);
    }
}
