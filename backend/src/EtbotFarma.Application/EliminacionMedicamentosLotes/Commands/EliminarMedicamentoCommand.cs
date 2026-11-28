using EtbotFarma.Application.Common.Messaging;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos;

namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;

public sealed record EliminarMedicamentoCommand(int IdMedicamento, string Motivo) : ICommand<EliminacionRealizadaDto>;
