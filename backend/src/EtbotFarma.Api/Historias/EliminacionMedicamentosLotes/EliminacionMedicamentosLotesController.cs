using EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EtbotFarma.Api.Historias.EliminacionMedicamentosLotes;

[ApiController]
[Route("api/inventario")]
public sealed class EliminacionMedicamentosLotesController(ISender sender) : ControllerBase
{
    [HttpGet("medicamentos/{idMedicamento:int}/resumen-eliminacion")]
    public async Task<ActionResult<ResumenEliminacionMedicamentoResponse>> ConsultarResumen(
        int idMedicamento,
        CancellationToken cancellationToken)
    {
        var resumen = await sender.Send(new ConsultarResumenEliminacionMedicamentoQuery(idMedicamento), cancellationToken);

        return Ok(new ResumenEliminacionMedicamentoResponse(
            resumen.IdMedicamento, resumen.NombreMedicamento, resumen.LotesActivos, resumen.UnidadesTotales, resumen.LotesCaducados));
    }

    [HttpPost("lotes/{idLote:int}/eliminacion")]
    public async Task<ActionResult<EliminacionRealizadaResponse>> EliminarLote(
        int idLote,
        [FromBody] EliminarRequest request,
        CancellationToken cancellationToken)
    {
        var resultado = await sender.Send(new EliminarLoteCommand(idLote, request.Motivo ?? string.Empty), cancellationToken);

        return Ok(new EliminacionRealizadaResponse(
            resultado.IdMedicamento, resultado.NombreMedicamento, resultado.LotesEliminados, resultado.UnidadesDadasDeBaja, resultado.Mensaje));
    }

    [HttpPost("medicamentos/{idMedicamento:int}/eliminacion")]
    public async Task<ActionResult<EliminacionRealizadaResponse>> EliminarMedicamento(
        int idMedicamento,
        [FromBody] EliminarRequest request,
        CancellationToken cancellationToken)
    {
        var resultado = await sender.Send(new EliminarMedicamentoCommand(idMedicamento, request.Motivo ?? string.Empty), cancellationToken);

        return Ok(new EliminacionRealizadaResponse(
            resultado.IdMedicamento, resultado.NombreMedicamento, resultado.LotesEliminados, resultado.UnidadesDadasDeBaja, resultado.Mensaje));
    }
}
