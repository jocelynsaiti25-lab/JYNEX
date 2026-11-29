namespace EtbotFarma.Sdk.Modelos;

public sealed record FiltroBitacora(
    DateOnly? Desde = null,
    DateOnly? Hasta = null,
    int? IdUsuario = null,
    int? IdMedicamento = null,
    string? Tipo = null,
    int Pagina = 1,
    int TamanoPagina = 20);

public sealed record DetalleBitacora(int IdLote, string NumeroLote, int Cantidad);

public sealed record MovimientoBitacora(
    int IdMovimiento,
    DateTime Fecha,
    int IdUsuario,
    string Usuario,
    string Tipo,
    int IdMedicamento,
    string Medicamento,
    string Presentacion,
    string Concentracion,
    int CantidadTotal,
    string? Motivo,
    IReadOnlyList<DetalleBitacora> Lotes);

public sealed record PaginaBitacora(
    IReadOnlyList<MovimientoBitacora> Movimientos,
    int Pagina,
    int TamanoPagina,
    int Total,
    int TotalPaginas);

public sealed record MedicamentoBitacora(
    int IdMedicamento,
    string NombreComercial,
    string NombreSustancia,
    string Presentacion,
    string Concentracion);
