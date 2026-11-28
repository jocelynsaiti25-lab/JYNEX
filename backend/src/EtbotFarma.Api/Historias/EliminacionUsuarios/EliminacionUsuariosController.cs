using EtbotFarma.Application.EliminacionUsuarios.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EtbotFarma.Api.Historias.EliminacionUsuarios;

[ApiController]
[Route("api/usuarios")]
[Authorize(Roles = "Administrador")]
public sealed class EliminacionUsuariosController(ISender sender) : ControllerBase
{
    [HttpDelete("{idUsuario:int}")]
    public async Task<ActionResult<UsuarioEliminadoResponse>> Eliminar(int idUsuario, CancellationToken cancellationToken)
    {
        var resultado = await sender.Send(new EliminarUsuarioCommand(idUsuario), cancellationToken);

        return Ok(new UsuarioEliminadoResponse(
            resultado.IdUsuario, resultado.NombreUsuario, resultado.NombreCompleto, resultado.SesionesCerradas));
    }
}
