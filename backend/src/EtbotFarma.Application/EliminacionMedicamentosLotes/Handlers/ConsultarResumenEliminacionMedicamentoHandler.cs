using EtbotFarma.Application.Common.Exceptions;
using EtbotFarma.Application.Common.Interfaces;
using EtbotFarma.Application.Common.Interfaces.Repositorios;
using EtbotFarma.Application.Common.Messaging;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Queries;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Validators;

namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Handlers;

public sealed class ConsultarResumenEliminacionMedicamentoHandler(
    ILoteRepository lotes,
    IMedicamentoRepository medicamentos,
    IUsuarioActual usuarioActual,
    IDateTimeProvider reloj)
    : IQueryHandler<ConsultarResumenEliminacionMedicamentoQuery, ResumenEliminacionMedicamentoDto>
{
    public async Task<ResumenEliminacionMedicamentoDto> Handle(
        ConsultarResumenEliminacionMedicamentoQuery query,
        CancellationToken cancellationToken)
    {
        if (usuarioActual.IdUsuario is null)
        {
            throw new NoAutenticadoException();
        }

        var medicamento = await medicamentos.ObtenerPorIdAsync(query.IdMedicamento, cancellationToken);
        if (medicamento is null || !medicamento.Activo)
        {
            throw new NoEncontradoException(EliminarMedicamentoValidator.MensajeMedicamentoNoExiste);
        }

        var lotesActivos = await lotes.ObtenerPorMedicamentosAsync([medicamento.Id], cancellationToken);
        var hoy = reloj.Hoy;

        return new ResumenEliminacionMedicamentoDto(
            medicamento.Id,
            medicamento.NombreComercial,
            lotesActivos.Count,
            lotesActivos.Sum(lote => lote.Stock),
            lotesActivos.Count(lote => lote.EstaCaducado(hoy)));
    }
}
