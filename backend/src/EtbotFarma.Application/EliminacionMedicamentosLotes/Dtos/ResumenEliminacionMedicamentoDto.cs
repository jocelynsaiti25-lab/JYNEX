namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos;

public sealed record ResumenEliminacionMedicamentoDto(
    int IdMedicamento,
    string NombreMedicamento,
    int LotesActivos,
    int UnidadesTotales,
    int LotesCaducados);
