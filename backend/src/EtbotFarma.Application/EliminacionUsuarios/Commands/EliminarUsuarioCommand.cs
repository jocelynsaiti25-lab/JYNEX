using EtbotFarma.Application.Common.Messaging;
using EtbotFarma.Application.EliminacionUsuarios.Dtos;

namespace EtbotFarma.Application.EliminacionUsuarios.Commands;

public sealed record EliminarUsuarioCommand(int IdUsuario) : ICommand<UsuarioEliminadoDto>;
