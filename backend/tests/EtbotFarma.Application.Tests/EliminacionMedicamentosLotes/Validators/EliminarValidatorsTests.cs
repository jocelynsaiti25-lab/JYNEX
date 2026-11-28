using EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Queries;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Validators;

namespace EtbotFarma.Application.Tests.EliminacionMedicamentosLotes.Validators;

public class EliminarValidatorsTests
{
    private readonly EliminarLoteValidator _lote = new();
    private readonly EliminarMedicamentoValidator _medicamento = new();
    private readonly ConsultarResumenEliminacionMedicamentoValidator _resumen = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Un_id_de_lote_no_valido_se_rechaza(int idLote)
    {
        var resultado = _lote.Validate(new EliminarLoteCommand(idLote, "Motivo"));

        Assert.Contains(resultado.Errors, e => e.ErrorMessage == EliminarLoteValidator.MensajeLoteNoExiste);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Un_id_de_medicamento_no_valido_se_rechaza(int idMedicamento)
    {
        var resultado = _medicamento.Validate(new EliminarMedicamentoCommand(idMedicamento, "Motivo"));

        Assert.Contains(resultado.Errors, e => e.ErrorMessage == EliminarMedicamentoValidator.MensajeMedicamentoNoExiste);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void El_motivo_es_obligatorio(string motivo)
    {
        var deLote = _lote.Validate(new EliminarLoteCommand(5, motivo));
        var deMedicamento = _medicamento.Validate(new EliminarMedicamentoCommand(5, motivo));

        Assert.Contains(deLote.Errors, e => e.ErrorMessage == EliminarLoteValidator.MensajeMotivoObligatorio);
        Assert.Contains(deMedicamento.Errors, e => e.ErrorMessage == EliminarLoteValidator.MensajeMotivoObligatorio);
    }

    [Fact]
    public void El_motivo_no_puede_pasar_de_200_caracteres()
    {
        var largo = new string('a', 201);

        var deLote = _lote.Validate(new EliminarLoteCommand(5, largo));
        var deMedicamento = _medicamento.Validate(new EliminarMedicamentoCommand(5, largo));

        Assert.Contains(deLote.Errors, e => e.ErrorMessage == EliminarLoteValidator.MensajeMotivoLargo);
        Assert.Contains(deMedicamento.Errors, e => e.ErrorMessage == EliminarLoteValidator.MensajeMotivoLargo);
    }

    [Fact]
    public void Un_motivo_de_200_caracteres_es_valido()
    {
        var motivo = new string('a', 200);

        Assert.True(_lote.Validate(new EliminarLoteCommand(5, motivo)).IsValid);
        Assert.True(_medicamento.Validate(new EliminarMedicamentoCommand(5, motivo)).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void El_resumen_rechaza_un_id_de_medicamento_no_valido(int idMedicamento)
    {
        var resultado = _resumen.Validate(new ConsultarResumenEliminacionMedicamentoQuery(idMedicamento));

        Assert.Contains(resultado.Errors, e => e.ErrorMessage == EliminarMedicamentoValidator.MensajeMedicamentoNoExiste);
    }

    [Fact]
    public void El_resumen_acepta_un_id_de_medicamento_valido()
    {
        Assert.True(_resumen.Validate(new ConsultarResumenEliminacionMedicamentoQuery(5)).IsValid);
    }
}
