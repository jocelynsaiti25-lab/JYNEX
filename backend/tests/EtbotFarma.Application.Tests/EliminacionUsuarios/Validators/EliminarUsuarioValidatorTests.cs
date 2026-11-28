using EtbotFarma.Application.EliminacionUsuarios.Commands;
using EtbotFarma.Application.EliminacionUsuarios.Validators;

namespace EtbotFarma.Application.Tests.EliminacionUsuarios.Validators;

public class EliminarUsuarioValidatorTests
{
    private readonly EliminarUsuarioValidator _validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Un_id_no_valido_se_rechaza(int idUsuario)
    {
        var resultado = _validator.Validate(new EliminarUsuarioCommand(idUsuario));

        Assert.Contains(resultado.Errors, e => e.ErrorMessage == EliminarUsuarioValidator.MensajeUsuarioNoExiste);
    }

    [Fact]
    public void Un_id_positivo_es_valido()
    {
        Assert.True(_validator.Validate(new EliminarUsuarioCommand(5)).IsValid);
    }
}
