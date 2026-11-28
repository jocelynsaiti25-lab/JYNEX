using EtbotFarma.Domain.Common;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Domain.Tests.Entities;

public class EliminacionMedicamentoLoteDomainTests
{
    private static readonly DateTime Ahora = new(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc);

    private static Lote CrearLote(int stock = 40, bool activo = true) =>
        Lote.Reconstruir(5, 1, "L-2301", new DateOnly(2027, 6, 1), stock, new DateOnly(2026, 1, 10), activo);

    private static Medicamento CrearMedicamento(bool activo = true) =>
        Medicamento.Reconstruir(1, "Paracetamol", "Paracetamol", "Tabletas", "500 mg", false, 5, activo, Ahora);

    [Fact]
    public void Eliminar_un_lote_devuelve_sus_unidades_lo_deja_en_cero_e_inactivo()
    {
        var lote = CrearLote(40);

        var unidades = lote.Eliminar();

        Assert.Equal(40, unidades);
        Assert.Equal(0, lote.Stock);
        Assert.False(lote.Activo);
    }

    [Fact]
    public void Eliminar_un_lote_sin_unidades_devuelve_cero()
    {
        var lote = CrearLote(0);

        Assert.Equal(0, lote.Eliminar());
        Assert.False(lote.Activo);
    }

    [Fact]
    public void Un_lote_ya_eliminado_no_se_vuelve_a_eliminar()
    {
        var lote = CrearLote(10, activo: false);

        var error = Assert.Throws<DomainException>(() => lote.Eliminar());

        Assert.Equal("El lote ya está eliminado.", error.Message);
    }

    [Fact]
    public void Un_lote_nuevo_nace_activo()
    {
        var lote = Lote.Crear(1, "L-1", new DateOnly(2027, 1, 1), 5, new DateOnly(2026, 11, 28));

        Assert.True(lote.Activo);
    }

    [Fact]
    public void Eliminar_un_medicamento_lo_deja_inactivo()
    {
        var medicamento = CrearMedicamento();

        medicamento.Eliminar();

        Assert.False(medicamento.Activo);
    }

    [Fact]
    public void Un_medicamento_ya_eliminado_no_se_vuelve_a_eliminar()
    {
        var medicamento = CrearMedicamento(activo: false);

        var error = Assert.Throws<DomainException>(() => medicamento.Eliminar());

        Assert.Equal("El medicamento ya está eliminado.", error.Message);
    }

    [Fact]
    public void La_baja_por_eliminacion_suma_las_unidades_y_trae_un_detalle_por_lote()
    {
        var movimiento = Movimiento.CrearBajaPorEliminacion(
            1, 3, [(5, 10), (6, 4)], "  Producto retirado por el proveedor  ", Ahora);

        Assert.Equal(Movimiento.TipoBaja, movimiento.Tipo);
        Assert.Equal(14, movimiento.CantidadTotal);
        Assert.Equal("Producto retirado por el proveedor", movimiento.Motivo);
        Assert.Equal(2, movimiento.Detalles.Count);
        Assert.Contains(movimiento.Detalles, d => d.IdLote == 5 && d.Cantidad == 10);
        Assert.Contains(movimiento.Detalles, d => d.IdLote == 6 && d.Cantidad == 4);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void La_baja_por_eliminacion_exige_motivo(string motivo)
    {
        var error = Assert.Throws<DomainException>(() =>
            Movimiento.CrearBajaPorEliminacion(1, 3, [(5, 10)], motivo, Ahora));

        Assert.Equal("El motivo es obligatorio.", error.Message);
    }

    [Fact]
    public void La_baja_por_eliminacion_rechaza_un_motivo_de_mas_de_200_caracteres()
    {
        var error = Assert.Throws<DomainException>(() =>
            Movimiento.CrearBajaPorEliminacion(1, 3, [(5, 10)], new string('a', 201), Ahora));

        Assert.Equal("El motivo no puede tener más de 200 caracteres.", error.Message);
    }

    [Fact]
    public void La_baja_por_eliminacion_exige_al_menos_un_lote_con_unidades()
    {
        Assert.Throws<DomainException>(() => Movimiento.CrearBajaPorEliminacion(1, 3, [], "Motivo", Ahora));
        Assert.Throws<DomainException>(() => Movimiento.CrearBajaPorEliminacion(1, 3, [(5, 0)], "Motivo", Ahora));
    }
}
