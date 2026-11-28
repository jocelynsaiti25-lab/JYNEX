using EtbotFarma.Application.Common.Exceptions;
using EtbotFarma.Application.Common.Interfaces;
using EtbotFarma.Application.Common.Interfaces.Repositorios;
using EtbotFarma.Application.Common.Messaging;
using EtbotFarma.Application.EliminacionUsuarios.Commands;
using EtbotFarma.Application.EliminacionUsuarios.Dtos;
using EtbotFarma.Application.EliminacionUsuarios.Validators;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Application.EliminacionUsuarios.Handlers;

public sealed class EliminarUsuarioHandler(
    IUsuarioRepository usuarios,
    ISesionRepository sesiones,
    IAuditoriaRepository auditorias,
    IUsuarioActual usuarioActual,
    IUnitOfWork unitOfWork,
    IDateTimeProvider reloj) : ICommandHandler<EliminarUsuarioCommand, UsuarioEliminadoDto>
{
    public async Task<UsuarioEliminadoDto> Handle(EliminarUsuarioCommand command, CancellationToken cancellationToken)
    {
        var idAdministrador = usuarioActual.IdUsuario ?? throw new NoAutenticadoException();
        var ahora = reloj.UtcNow.UtcDateTime;

        var usuario = await usuarios.ObtenerPorIdAsync(command.IdUsuario, cancellationToken);
        if (usuario is null || !usuario.Activo)
        {
            throw new NoEncontradoException(EliminarUsuarioValidator.MensajeUsuarioNoExiste);
        }

        var valorAnterior = usuario.DatosParaAuditoria();
        var administradoresActivos = await usuarios.ContarAdministradoresActivosAsync(cancellationToken);

        usuario.Eliminar(idAdministrador, administradoresActivos);
        await usuarios.DesactivarAsync(usuario, cancellationToken);

        var sesionesCerradas = await sesiones.CerrarSesionesDelUsuarioAsync(usuario.Id, ahora, cancellationToken);

        var auditoria = Auditoria.Crear(
            idAdministrador,
            Auditoria.EliminarUsuario,
            Auditoria.TablaUsuario,
            usuario.Id,
            valorAnterior,
            usuario.DatosParaAuditoria(),
            ahora);
        await auditorias.AgregarAsync(auditoria, cancellationToken);

        await unitOfWork.GuardarCambiosAsync(cancellationToken);

        return new UsuarioEliminadoDto(usuario.Id, usuario.NombreUsuario, usuario.NombreCompleto, sesionesCerradas);
    }
}
