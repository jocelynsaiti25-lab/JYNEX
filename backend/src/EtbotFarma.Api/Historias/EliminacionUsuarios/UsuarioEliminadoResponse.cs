namespace EtbotFarma.Api.Historias.EliminacionUsuarios;

public sealed record UsuarioEliminadoResponse(int IdUsuario, string NombreUsuario, string NombreCompleto, int SesionesCerradas);
