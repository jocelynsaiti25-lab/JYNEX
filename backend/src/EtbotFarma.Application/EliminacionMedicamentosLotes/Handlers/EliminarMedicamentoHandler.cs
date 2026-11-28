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

public sealed class EliminarMedicamentoHandler(
    ILoteRepository lotes,
    IMedicamentoRepository medicamentos,
    IMovimientoRepository movimientos,
    IAuditoriaRepository auditorias,
    IUsuarioActual usuarioActual,
    IUnitOfWork unitOfWork,
    IDateTimeProvider reloj) : ICommandHandler<EliminarMedicamentoCommand, EliminacionRealizadaDto>
{
    public async Task<EliminacionRealizadaDto> Handle(EliminarMedicamentoCommand command, CancellationToken cancellationToken)
    {
        var idUsuario = usuarioActual.IdUsuario ?? throw new NoAutenticadoException();
        var ahora = reloj.UtcNow.UtcDateTime;

        var medicamento = await medicamentos.ObtenerPorIdAsync(command.IdMedicamento, cancellationToken);
        if (medicamento is null || !medicamento.Activo)
        {
            throw new NoEncontradoException(EliminarMedicamentoValidator.MensajeMedicamentoNoExiste);
        }

        var lotesDelMedicamento = await lotes.ObtenerPorMedicamentoParaActualizarAsync(medicamento.Id, cancellationToken);
        var valorAnterior = medicamento.DatosParaAuditoria();

        medicamento.Eliminar();

        var conUnidades = new List<(int IdLote, int Cantidad)>();
        foreach (var lote in lotesDelMedicamento)
        {
            var unidades = lote.Eliminar();
            if (unidades <= 0)
            {
                continue;
            }

            if (!await lotes.DescontarStockAsync(lote.Id, unidades, cancellationToken))
            {
                throw new DomainException(Lote.MensajeNoElegible);
            }

            conUnidades.Add((lote.Id, unidades));
        }

        if (conUnidades.Count > 0)
        {
            var movimiento = Movimiento.CrearBajaPorEliminacion(medicamento.Id, idUsuario, conUnidades, command.Motivo, ahora);
            await movimientos.AgregarConDetallesAsync(movimiento, cancellationToken);
        }

        await lotes.DesactivarDeMedicamentoAsync(medicamento.Id, cancellationToken);
        await medicamentos.DesactivarAsync(medicamento.Id, cancellationToken);

        await auditorias.AgregarAsync(
            Auditoria.Crear(idUsuario, Auditoria.EliminarMedicamento, Auditoria.TablaMedicamento, medicamento.Id, valorAnterior, null, ahora),
            cancellationToken);

        await unitOfWork.GuardarCambiosAsync(cancellationToken);

        return new EliminacionRealizadaDto(
            medicamento.Id,
            $"{medicamento.NombreComercial} {medicamento.Concentracion} {medicamento.Presentacion}",
            lotesDelMedicamento.Count,
            conUnidades.Sum(lote => lote.Cantidad),
            "Medicamento eliminado");
    }
}
