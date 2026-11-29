namespace EtbotFarma.Sdk.Modelos;

public sealed record RegistrarMedicamentoRequest(
    string? NombreComercial,
    string? NombreSustancia,
    string? Presentacion,
    string? Concentracion,
    bool EsControlado,
    string? NumeroLote,
    string? FechaCaducidad,
    string? CantidadInicial);

public sealed record MedicamentoRegistrado(
    int IdMedicamento,
    string NombreComercial,
    string NombreSustancia,
    string Presentacion,
    string Concentracion,
    bool EsControlado,
    int IdLote,
    string NumeroLote,
    string FechaCaducidad,
    int Stock,
    string SemaforoCaducidad,
    bool SeRegistroEntrada,
    string Mensaje);

public sealed record MedicamentoParaEditar(
    int IdMedicamento,
    string NombreComercial,
    string NombreSustancia,
    string Presentacion,
    string Concentracion,
    bool EsControlado,
    int ExistenciasTotales,
    string SemaforoCaducidad);

public sealed record EditarMedicamentoRequest(
    string? NombreComercial,
    string? NombreSustancia,
    string? Presentacion,
    string? Concentracion,
    bool EsControlado);

public sealed record MedicamentoEditado(
    int IdMedicamento,
    string NombreComercial,
    string NombreSustancia,
    string Presentacion,
    string Concentracion,
    bool EsControlado,
    bool SeGuardaronCambios,
    string Mensaje);

public sealed record MedicamentoStock(
    int IdMedicamento,
    string NombreComercial,
    string NombreSustancia,
    string Presentacion,
    string Concentracion,
    int StockMinimo,
    int ExistenciasVigentes,
    int ExistenciasCaducadas,
    bool TieneLotesCaducados,
    bool EnStockBajo,
    bool EstaAgotado);

public sealed record StockMinimoActualizado(int IdMedicamento, int StockMinimo, string Mensaje);
