using EtbotFarma.Application.Common.Exceptions;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Handlers;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Queries;
using EtbotFarma.Application.Tests.Falsos;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Application.Tests.EliminacionMedicamentosLotes.Handlers;

public class ConsultarResumenEliminacionMedicamentoHandlerTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    private readonly LoteRepositoryFalso _lotes = new();
    private readonly MedicamentoRepositoryFalso _medicamentos = new();
    private readonly UsuarioActualFalso _usuarioActual = new() { IdUsuario = 3, NombreUsuario = "rosa", Rol = "Empleado" };
    private readonly ConsultarResumenEliminacionMedicamentoHandler _handler;

    public ConsultarResumenEliminacionMedicamentoHandlerTests()
    {
        _medicamentos.Medicamentos.Add(
            Medicamento.Reconstruir(1, "Paracetamol", "Paracetamol", "Tabletas", "500 mg", false, 5, true, Ahora.UtcDateTime));
        _medicamentos.Medicamentos.Add(
            Medicamento.Reconstruir(2, "Ibuprofeno", "Ibuprofeno", "Tabletas", "400 mg", false, 5, true, Ahora.UtcDateTime));

        _handler = new ConsultarResumenEliminacionMedicamentoHandler(
            _lotes, _medicamentos, _usuarioActual, new RelojFalso(Ahora));
    }

    private static Lote NuevoLote(int id, int idMedicamento, int stock, DateOnly caducidad, bool activo = true) =>
        Lote.Reconstruir(id, idMedicamento, $"L-{id}", caducidad, stock, new DateOnly(2026, 1, 10), activo);

    private Task<ResumenEliminacionMedicamentoDto> ConsultarAsync(int idMedicamento) =>
        _handler.Handle(new ConsultarResumenEliminacionMedicamentoQuery(idMedicamento), CancellationToken.None);

    [Fact]
    public async Task Cuenta_tambien_los_lotes_activos_sin_existencias()
    {
        _lotes.Lotes.Add(NuevoLote(5, 1, 10, new DateOnly(2027, 6, 1)));
        _lotes.Lotes.Add(NuevoLote(6, 1, 5, new DateOnly(2027, 8, 1)));
        _lotes.Lotes.Add(NuevoLote(7, 1, 0, new DateOnly(2027, 9, 1)));

        var resumen = await ConsultarAsync(1);

        Assert.Equal(3, resumen.LotesActivos);
        Assert.Equal(15, resumen.UnidadesTotales);
        Assert.Equal("Paracetamol", resumen.NombreMedicamento);
    }

    [Fact]
    public async Task No_cuenta_los_lotes_ya_eliminados_ni_los_de_otros_medicamentos()
    {
        _lotes.Lotes.Add(NuevoLote(5, 1, 10, new DateOnly(2027, 6, 1)));
        _lotes.Lotes.Add(NuevoLote(6, 1, 0, new DateOnly(2027, 8, 1), activo: false));
        _lotes.Lotes.Add(NuevoLote(8, 2, 25, new DateOnly(2027, 6, 1)));

        var resumen = await ConsultarAsync(1);

        Assert.Equal(1, resumen.LotesActivos);
        Assert.Equal(10, resumen.UnidadesTotales);
    }

    [Fact]
    public async Task Cuenta_los_lotes_caducados_con_la_regla_de_caducidad_existente()
    {
        _lotes.Lotes.Add(NuevoLote(5, 1, 10, new DateOnly(2027, 6, 1)));
        _lotes.Lotes.Add(NuevoLote(6, 1, 4, new DateOnly(2026, 11, 20)));
        _lotes.Lotes.Add(NuevoLote(7, 1, 0, new DateOnly(2026, 11, 28)));

        var resumen = await ConsultarAsync(1);

        Assert.Equal(3, resumen.LotesActivos);
        Assert.Equal(2, resumen.LotesCaducados);
        Assert.Equal(14, resumen.UnidadesTotales);
    }

    [Fact]
    public async Task Un_medicamento_sin_lotes_devuelve_ceros()
    {
        var resumen = await ConsultarAsync(1);

        Assert.Equal(0, resumen.LotesActivos);
        Assert.Equal(0, resumen.UnidadesTotales);
        Assert.Equal(0, resumen.LotesCaducados);
    }

    [Fact]
    public async Task El_resumen_coincide_con_lo_que_elimina_el_handler_de_eliminacion()
    {
        _lotes.Lotes.Add(NuevoLote(5, 1, 10, new DateOnly(2027, 6, 1)));
        _lotes.Lotes.Add(NuevoLote(6, 1, 5, new DateOnly(2026, 1, 1)));
        _lotes.Lotes.Add(NuevoLote(7, 1, 0, new DateOnly(2027, 9, 1)));
        var resumen = await ConsultarAsync(1);

        var eliminar = new EliminarMedicamentoHandler(
            _lotes, _medicamentos, new MovimientoRepositoryFalso(), new AuditoriaRepositoryFalso(),
            _usuarioActual, new UnitOfWorkFalso(), new RelojFalso(Ahora));
        var resultado = await eliminar.Handle(
            new EtbotFarma.Application.EliminacionMedicamentosLotes.Commands.EliminarMedicamentoCommand(1, "Motivo"),
            CancellationToken.None);

        Assert.Equal(resumen.LotesActivos, resultado.LotesEliminados);
        Assert.Equal(resumen.UnidadesTotales, resultado.UnidadesDadasDeBaja);
    }

    [Fact]
    public async Task Un_medicamento_inexistente_o_eliminado_responde_no_encontrado()
    {
        _medicamentos.Medicamentos[1] = Medicamento.Reconstruir(2, "Ibuprofeno", "Ibuprofeno", "Tabletas", "400 mg", false, 5, false, Ahora.UtcDateTime);

        await Assert.ThrowsAsync<NoEncontradoException>(() => ConsultarAsync(999));
        await Assert.ThrowsAsync<NoEncontradoException>(() => ConsultarAsync(2));
    }

    [Fact]
    public async Task Sin_sesion_no_se_puede_consultar()
    {
        _usuarioActual.IdUsuario = null;

        await Assert.ThrowsAsync<NoAutenticadoException>(() => ConsultarAsync(1));
    }
}
