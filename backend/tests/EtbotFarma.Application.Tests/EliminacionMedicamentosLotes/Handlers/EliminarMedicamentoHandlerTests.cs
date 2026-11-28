using EtbotFarma.Application.Common.Exceptions;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Handlers;
using EtbotFarma.Application.Tests.Falsos;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Application.Tests.EliminacionMedicamentosLotes.Handlers;

public class EliminarMedicamentoHandlerTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    private const int IdUsuario = 3;

    private readonly LoteRepositoryFalso _lotes = new();
    private readonly MedicamentoRepositoryFalso _medicamentos = new();
    private readonly MovimientoRepositoryFalso _movimientos = new();
    private readonly AuditoriaRepositoryFalso _auditorias = new();
    private readonly UnitOfWorkFalso _unitOfWork = new();
    private readonly UsuarioActualFalso _usuarioActual = new() { IdUsuario = IdUsuario, NombreUsuario = "rosa", Rol = "Empleado" };
    private readonly EliminarMedicamentoHandler _handler;

    public EliminarMedicamentoHandlerTests()
    {
        _medicamentos.Medicamentos.Add(
            Medicamento.Reconstruir(1, "Paracetamol", "Paracetamol", "Tabletas", "500 mg", false, 5, true, Ahora.UtcDateTime));
        _medicamentos.Medicamentos.Add(
            Medicamento.Reconstruir(2, "Ibuprofeno", "Ibuprofeno", "Tabletas", "400 mg", false, 5, true, Ahora.UtcDateTime));
        _lotes.Lotes.Add(Lote.Reconstruir(5, 1, "L-A", new DateOnly(2027, 6, 1), 40, new DateOnly(2026, 1, 10)));
        _lotes.Lotes.Add(Lote.Reconstruir(6, 1, "L-B", new DateOnly(2028, 6, 1), 10, new DateOnly(2026, 2, 10)));
        _lotes.Lotes.Add(Lote.Reconstruir(7, 1, "L-C", new DateOnly(2000, 1, 1), 0, new DateOnly(2025, 1, 10)));
        _lotes.Lotes.Add(Lote.Reconstruir(8, 2, "L-D", new DateOnly(2027, 6, 1), 25, new DateOnly(2026, 1, 10)));

        _handler = new EliminarMedicamentoHandler(
            _lotes, _medicamentos, _movimientos, _auditorias, _usuarioActual, _unitOfWork, new RelojFalso(Ahora));
    }

    private Task<EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos.EliminacionRealizadaDto> EliminarAsync(
        int idMedicamento, string motivo = "Ya no se vende")
        => _handler.Handle(new EliminarMedicamentoCommand(idMedicamento, motivo), CancellationToken.None);

    [Fact]
    public async Task Elimina_el_medicamento_y_todos_sus_lotes()
    {
        var resultado = await EliminarAsync(1);

        Assert.Equal(new[] { 1 }, _medicamentos.Desactivados);
        Assert.Equal(new[] { 5, 6, 7 }, _lotes.Desactivados.OrderBy(id => id).ToArray());
        Assert.Equal(3, resultado.LotesEliminados);
        Assert.Equal("Medicamento eliminado", resultado.Mensaje);
        Assert.Equal(1, _unitOfWork.VecesGuardado);
    }

    [Fact]
    public async Task Registra_una_sola_baja_con_un_detalle_por_cada_lote_con_unidades()
    {
        var resultado = await EliminarAsync(1);

        var movimiento = Assert.Single(_movimientos.Movimientos);
        Assert.Equal(Movimiento.TipoBaja, movimiento.Tipo);
        Assert.Equal(50, movimiento.CantidadTotal);
        Assert.Equal("Ya no se vende", movimiento.Motivo);
        Assert.Equal(2, movimiento.Detalles.Count);
        Assert.Contains(movimiento.Detalles, d => d.IdLote == 5 && d.Cantidad == 40);
        Assert.Contains(movimiento.Detalles, d => d.IdLote == 6 && d.Cantidad == 10);
        Assert.DoesNotContain(movimiento.Detalles, d => d.IdLote == 7);
        Assert.Equal(50, resultado.UnidadesDadasDeBaja);
    }

    [Fact]
    public async Task Un_medicamento_sin_unidades_se_elimina_sin_crear_movimiento()
    {
        _lotes.Lotes[0] = Lote.Reconstruir(5, 1, "L-A", new DateOnly(2027, 6, 1), 0, new DateOnly(2026, 1, 10));
        _lotes.Lotes[1] = Lote.Reconstruir(6, 1, "L-B", new DateOnly(2028, 6, 1), 0, new DateOnly(2026, 2, 10));

        var resultado = await EliminarAsync(1);

        Assert.Empty(_movimientos.Movimientos);
        Assert.Equal(0, resultado.UnidadesDadasDeBaja);
        Assert.Equal(new[] { 1 }, _medicamentos.Desactivados);
    }

    [Fact]
    public async Task Un_medicamento_sin_lotes_se_elimina()
    {
        _medicamentos.Medicamentos.Add(
            Medicamento.Reconstruir(3, "Sin lotes", "Sustancia", "Jarabe", "100 ml", false, 0, true, Ahora.UtcDateTime));

        var resultado = await EliminarAsync(3);

        Assert.Equal(0, resultado.LotesEliminados);
        Assert.Equal(new[] { 3 }, _medicamentos.Desactivados);
        Assert.Empty(_movimientos.Movimientos);
    }

    [Fact]
    public async Task No_toca_los_lotes_de_otros_medicamentos()
    {
        await EliminarAsync(1);

        Assert.DoesNotContain(8, _lotes.Desactivados);
        Assert.DoesNotContain(2, _medicamentos.Desactivados);
    }

    [Fact]
    public async Task Registra_la_auditoria_de_la_eliminacion()
    {
        await EliminarAsync(1);

        var registro = Assert.Single(_auditorias.Registros);
        Assert.Equal(Auditoria.EliminarMedicamento, registro.Accion);
        Assert.Equal(Auditoria.TablaMedicamento, registro.TablaAfectada);
        Assert.Equal(1, registro.IdRegistro);
        Assert.Equal(IdUsuario, registro.IdUsuario);
    }

    [Fact]
    public async Task Un_medicamento_que_no_existe_responde_no_encontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => EliminarAsync(999));

        Assert.Equal(0, _unitOfWork.VecesGuardado);
    }

    [Fact]
    public async Task Un_medicamento_ya_eliminado_responde_no_encontrado()
    {
        _medicamentos.Medicamentos[0] = Medicamento.Reconstruir(1, "Paracetamol", "Paracetamol", "Tabletas", "500 mg", false, 5, false, Ahora.UtcDateTime);

        await Assert.ThrowsAsync<NoEncontradoException>(() => EliminarAsync(1));

        Assert.Empty(_movimientos.Movimientos);
    }

    [Fact]
    public async Task Sin_sesion_no_se_puede_eliminar()
    {
        _usuarioActual.IdUsuario = null;

        await Assert.ThrowsAsync<NoAutenticadoException>(() => EliminarAsync(1));

        Assert.Empty(_medicamentos.Desactivados);
    }
}
