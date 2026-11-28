namespace EtbotFarma.Application.EliminacionUsuarios.Dtos;

public sealed record UsuarioEliminadoDto(int IdUsuario, string NombreUsuario, string NombreCompleto, int SesionesCerradas);
