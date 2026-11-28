using EtbotFarma.Application.Common.Exceptions;
using EtbotFarma.Application.Common.Interfaces;
using EtbotFarma.Application.Common.Interfaces.Repositorios;
using EtbotFarma.Application.Common.Messaging;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Validators;
using EtbotFarma.Domain.Common;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Handlers;

public sealed class EliminarLoteHandler(
    ILoteRepository lotes,
    IMedicamentoRepository medicamentos,
    IMovimientoRepository movimientos,
    IAuditoriaRepository auditorias,
    IUsuarioActual usuarioActual,
    IUnitOfWork unitOfWork,
    IDateTimeProvider reloj) : ICommandHandler<EliminarLoteCommand, EliminacionRealizadaDto>
{
    public async Task<EliminacionRealizadaDto> Handle(EliminarLoteCommand command, CancellationToken cancellationToken)
    {
        var idUsuario = usuarioActual.IdUsuario ?? throw new NoAutenticadoException();
        var ahora = reloj.UtcNow.UtcDateTime;

        var lote = await lotes.ObtenerPorIdParaActualizarAsync(command.IdLote, cancellationToken)
            ?? throw new NoEncontradoException(EliminarLoteValidator.MensajeLoteNoExiste);

        var medicamento = await medicamentos.ObtenerPorIdAsync(lote.IdMedicamento, cancellationToken);
        if (medicamento is null || !medicamento.Activo)
        {
            throw new NoEncontradoException(EliminarLoteValidator.MensajeLoteNoExiste);
        }

        var valorAnterior = lote.DatosParaAuditoria(lote.Stock);
        var unidades = lote.Eliminar();

        if (unidades > 0)
        {
            var movimiento = Movimiento.CrearBajaPorEliminacion(
                medicamento.Id, idUsuario, [(lote.Id, unidades)], command.Motivo, ahora);

            if (!await lotes.DescontarStockAsync(lote.Id, unidades, cancellationToken))
            {
                throw new DomainException(Lote.MensajeNoElegible);
            }

            await movimientos.AgregarConDetallesAsync(movimiento, cancellationToken);
        }

        await lotes.DesactivarAsync(lote.Id, cancellationToken);

        await auditorias.AgregarAsync(
            Auditoria.Crear(idUsuario, Auditoria.EliminarLote, Auditoria.TablaLote, lote.Id, valorAnterior, lote.DatosParaAuditoria(0), ahora),
            cancellationToken);

        await unitOfWork.GuardarCambiosAsync(cancellationToken);

        return new EliminacionRealizadaDto(
            medicamento.Id,
            $"{medicamento.NombreComercial} {medicamento.Concentracion} {medicamento.Presentacion}",
            1,
            unidades,
            "Lote eliminado");
    }
}
