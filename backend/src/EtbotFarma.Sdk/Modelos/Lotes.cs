namespace EtbotFarma.Sdk.Modelos;

public sealed record MedicamentoActivo(
    int IdMedicamento,
    string NombreComercial,
    string NombreSustancia,
    string Presentacion,
    string Concentracion,
    bool EsControlado,
    int StockMinimo,
    int ExistenciasTotales,
    string SemaforoGeneral,
    bool EstaAgotado,
    bool EnStockBajo);

public sealed record RegistrarEntradaLoteRequest(
    int? IdMedicamento,
    string? NumeroLote,
    string? FechaCaducidad,
    string? Cantidad);

public sealed record EntradaLoteRegistrada(
    int IdLote,
    int IdMedicamento,
    string NombreMedicamento,
    string NumeroLote,
    string FechaCaducidad,
    int CantidadIngresada,
    string SemaforoLote,
    int ExistenciasTotalesActualizadas,
    string SemaforoGeneralActualizado,
    bool EstaAgotado,
    bool EnStockBajo,
    string Mensaje);
