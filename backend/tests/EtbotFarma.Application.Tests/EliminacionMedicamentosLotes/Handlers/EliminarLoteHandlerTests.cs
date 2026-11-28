using EtbotFarma.Application.Common.Exceptions;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Handlers;
using EtbotFarma.Application.Tests.Falsos;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Application.Tests.EliminacionMedicamentosLotes.Handlers;

public class EliminarLoteHandlerTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    private const int IdUsuario = 3;

    private readonly LoteRepositoryFalso _lotes = new();
    private readonly MedicamentoRepositoryFalso _medicamentos = new();
    private readonly MovimientoRepositoryFalso _movimientos = new();
    private readonly AuditoriaRepositoryFalso _auditorias = new();
    private readonly UnitOfWorkFalso _unitOfWork = new();
    private readonly UsuarioActualFalso _usuarioActual = new() { IdUsuario = IdUsuario, NombreUsuario = "rosa", Rol = "Empleado" };
    private readonly EliminarLoteHandler _handler;

    public EliminarLoteHandlerTests()
    {
        _medicamentos.Medicamentos.Add(
            Medicamento.Reconstruir(1, "Paracetamol", "Paracetamol", "Tabletas", "500 mg", false, 5, true, Ahora.UtcDateTime));
        _lotes.Lotes.Add(Lote.Reconstruir(5, 1, "L-A", new DateOnly(2027, 6, 1), 40, new DateOnly(2026, 1, 10)));
        _lotes.Lotes.Add(Lote.Reconstruir(6, 1, "L-B", new DateOnly(2000, 1, 1), 0, new DateOnly(2025, 1, 10)));

        _handler = new EliminarLoteHandler(
            _lotes, _medicamentos, _movimientos, _auditorias, _usuarioActual, _unitOfWork, new RelojFalso(Ahora));
    }

    private Task<EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos.EliminacionRealizadaDto> EliminarAsync(
        int idLote, string motivo = "Producto retirado")
        => _handler.Handle(new EliminarLoteCommand(idLote, motivo), CancellationToken.None);

    [Fact]
    public async Task Un_lote_con_unidades_se_desactiva_y_registra_una_baja_con_el_motivo()
    {
        var resultado = await EliminarAsync(5);

        Assert.Contains(5, _lotes.Desactivados);
        var movimiento = Assert.Single(_movimientos.Movimientos);
        Assert.Equal(Movimiento.TipoBaja, movimiento.Tipo);
        Assert.Equal(40, movimiento.CantidadTotal);
        Assert.Equal("Producto retirado", movimiento.Motivo);
        Assert.Equal(IdUsuario, movimiento.IdUsuario);
        var detalle = Assert.Single(movimiento.Detalles);
        Assert.Equal(5, detalle.IdLote);
        Assert.Equal(40, detalle.Cantidad);
        Assert.Equal((5, 40), Assert.Single(_lotes.Descuentos));
        Assert.Equal(1, _unitOfWork.VecesGuardado);
        Assert.Equal(40, resultado.UnidadesDadasDeBaja);
        Assert.Equal(1, resultado.LotesEliminados);
        Assert.Equal("Lote eliminado", resultado.Mensaje);
    }

    [Fact]
    public async Task Un_lote_caducado_con_unidades_tambien_se_elimina()
    {
        _lotes.Lotes[1] = Lote.Reconstruir(6, 1, "L-B", new DateOnly(2000, 1, 1), 12, new DateOnly(2025, 1, 10));

        var resultado = await EliminarAsync(6);

        Assert.Equal(12, resultado.UnidadesDadasDeBaja);
        Assert.Equal(12, Assert.Single(_movimientos.Movimientos).CantidadTotal);
    }

    [Fact]
    public async Task Un_lote_sin_unidades_se_desactiva_sin_crear_movimiento()
    {
        var resultado = await EliminarAsync(6);

        Assert.Contains(6, _lotes.Desactivados);
        Assert.Empty(_movimientos.Movimientos);
        Assert.Equal(0, resultado.UnidadesDadasDeBaja);
        Assert.Equal(1, _unitOfWork.VecesGuardado);
    }

    [Fact]
    public async Task Registra_la_auditoria_de_la_eliminacion()
    {
        await EliminarAsync(5);

        var registro = Assert.Single(_auditorias.Registros);
        Assert.Equal(Auditoria.EliminarLote, registro.Accion);
        Assert.Equal(Auditoria.TablaLote, registro.TablaAfectada);
        Assert.Equal(5, registro.IdRegistro);
        Assert.Equal(IdUsuario, registro.IdUsuario);
    }

    [Fact]
    public async Task Eliminar_un_lote_no_toca_los_demas_lotes_ni_el_medicamento()
    {
        await EliminarAsync(5);

        Assert.DoesNotContain(6, _lotes.Desactivados);
        Assert.Empty(_medicamentos.Desactivados);
    }

    [Fact]
    public async Task Un_lote_que_no_existe_responde_no_encontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => EliminarAsync(999));

        Assert.Empty(_movimientos.Movimientos);
        Assert.Equal(0, _unitOfWork.VecesGuardado);
    }

    [Fact]
    public async Task Un_lote_ya_eliminado_responde_no_encontrado()
    {
        await EliminarAsync(5);

        await Assert.ThrowsAsync<NoEncontradoException>(() => EliminarAsync(5));

        Assert.Single(_movimientos.Movimientos);
        Assert.Equal(1, _unitOfWork.VecesGuardado);
    }

    [Fact]
    public async Task Un_lote_de_un_medicamento_eliminado_responde_no_encontrado()
    {
        _medicamentos.Medicamentos[0] = Medicamento.Reconstruir(1, "Paracetamol", "Paracetamol", "Tabletas", "500 mg", false, 5, false, Ahora.UtcDateTime);

        await Assert.ThrowsAsync<NoEncontradoException>(() => EliminarAsync(5));

        Assert.Empty(_lotes.Desactivados);
    }

    [Fact]
    public async Task Sin_sesion_no_se_puede_eliminar()
    {
        _usuarioActual.IdUsuario = null;

        await Assert.ThrowsAsync<NoAutenticadoException>(() => EliminarAsync(5));

        Assert.Empty(_lotes.Desactivados);
    }
}
