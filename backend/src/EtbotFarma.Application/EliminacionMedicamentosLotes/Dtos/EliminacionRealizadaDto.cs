namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos;

public sealed record EliminacionRealizadaDto(
    int IdMedicamento,
    string NombreMedicamento,
    int LotesEliminados,
    int UnidadesDadasDeBaja,
    string Mensaje);
