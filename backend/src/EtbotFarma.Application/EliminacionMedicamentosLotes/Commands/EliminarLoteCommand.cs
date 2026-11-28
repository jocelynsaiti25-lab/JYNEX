using EtbotFarma.Application.Common.Messaging;
using EtbotFarma.Application.EliminacionMedicamentosLotes.Dtos;

namespace EtbotFarma.Application.EliminacionMedicamentosLotes.Commands;

public sealed record EliminarLoteCommand(int IdLote, string Motivo) : ICommand<EliminacionRealizadaDto>;
