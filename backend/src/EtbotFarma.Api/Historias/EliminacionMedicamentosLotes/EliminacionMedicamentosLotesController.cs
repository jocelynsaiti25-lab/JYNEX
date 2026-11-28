using EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EtbotFarma.Api.Historias.EliminacionMedicamentosLotes;

[ApiController]
[Route("api/inventario")]
public sealed class EliminacionMedicamentosLotesController(ISender sender) : ControllerBase
{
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
