using EtbotFarma.Application.Common.Exceptions;
using EtbotFarma.Application.EliminacionUsuarios.Commands;
using EtbotFarma.Application.EliminacionUsuarios.Handlers;
using EtbotFarma.Application.Tests.Falsos;
using EtbotFarma.Domain.Common;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Application.Tests.EliminacionUsuarios.Handlers;

public class EliminarUsuarioHandlerTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);
    private const int IdAdmin = 1;
    private const int IdOtroAdmin = 2;
    private const int IdAna = 7;

    private readonly UsuarioRepositoryFalso _usuarios = new();
    private readonly SesionRepositoryFalso _sesiones = new();
    private readonly AuditoriaRepositoryFalso _auditorias = new();
    private readonly UnitOfWorkFalso _unitOfWork = new();
    private readonly UsuarioActualFalso _usuarioActual = new() { IdUsuario = IdAdmin, NombreUsuario = "admin", Rol = "Administrador" };
    private readonly Usuario _ana;
    private readonly Usuario _admin;
    private readonly Usuario _otroAdmin;
    private readonly EliminarUsuarioHandler _handler;

    public EliminarUsuarioHandlerTests()
    {
        var empleado = Rol.Reconstruir(Rol.Empleado, "Empleado");
        var administrador = Rol.Reconstruir(Rol.Administrador, "Administrador");
        var fecha = Ahora.UtcDateTime;

        _ana = Usuario.Reconstruir(IdAna, "Ana", "López", "ana", "ana@etbotfarma.com", "hash:Vieja2026", "5512345678", empleado, true, fecha);
        _admin = Usuario.Reconstruir(IdAdmin, "Admin", "Sistema", "admin", "admin@etbotfarma.com", "hash:Admin2026", "5500000000", administrador, true, fecha);
        _otroAdmin = Usuario.Reconstruir(IdOtroAdmin, "Otro", "Admin", "otro", "otro@etbotfarma.com", "hash:Otro2026", "5511111111", administrador, true, fecha);
        _usuarios.Usuarios.AddRange([_ana, _admin, _otroAdmin]);

        _sesiones.Sesiones.Add(Sesion.Iniciar(_ana, "h:pc-1", fecha.AddMinutes(-5), TimeSpan.FromMinutes(20)));
        _sesiones.Sesiones.Add(Sesion.Iniciar(_ana, "h:pc-2", fecha.AddMinutes(-3), TimeSpan.FromMinutes(20)));
        _sesiones.Sesiones.Add(Sesion.Iniciar(_admin, "h:admin", fecha.AddMinutes(-1), TimeSpan.FromMinutes(20)));

        _handler = new EliminarUsuarioHandler(_usuarios, _sesiones, _auditorias, _usuarioActual, _unitOfWork, new RelojFalso(Ahora));
    }

    private Task<EtbotFarma.Application.EliminacionUsuarios.Dtos.UsuarioEliminadoDto> EliminarAsync(int idUsuario)
        => _handler.Handle(new EliminarUsuarioCommand(idUsuario), CancellationToken.None);

    [Fact]
    public async Task Desactiva_al_usuario_y_confirma_una_sola_vez()
    {
        var resultado = await EliminarAsync(IdAna);

        Assert.False(_ana.Activo);
        Assert.Same(_ana, Assert.Single(_usuarios.Desactivados));
        Assert.Equal(1, _unitOfWork.VecesGuardado);
        Assert.Equal("ana", resultado.NombreUsuario);
    }

    [Fact]
    public async Task Cierra_las_sesiones_abiertas_del_usuario_eliminado_y_no_las_de_otros()
    {
        var resultado = await EliminarAsync(IdAna);

        Assert.Equal(2, resultado.SesionesCerradas);
        Assert.All(_sesiones.Sesiones.Where(s => s.IdUsuario == IdAna), s => Assert.True(s.Cerrada));
        Assert.All(_sesiones.Sesiones.Where(s => s.IdUsuario == IdAdmin), s => Assert.False(s.Cerrada));
    }

    [Fact]
    public async Task Registra_la_auditoria_sin_datos_sensibles()
    {
        await EliminarAsync(IdAna);

        var registro = Assert.Single(_auditorias.Registros);
        Assert.Equal(Auditoria.EliminarUsuario, registro.Accion);
        Assert.Equal(IdAdmin, registro.IdUsuario);
        Assert.Equal(IdAna, registro.IdRegistro);
        Assert.Contains("\"activo\":true", registro.ValorAnterior);
        Assert.Contains("\"activo\":false", registro.ValorNuevo);
        Assert.DoesNotContain("hash", registro.ValorAnterior + registro.ValorNuevo);
        Assert.DoesNotContain("5512345678", registro.ValorAnterior + registro.ValorNuevo);
    }

    [Fact]
    public async Task El_usuario_eliminado_ya_no_aparece_en_la_lista()
    {
        await EliminarAsync(IdAna);

        var lista = await _usuarios.ListarAsync(null, CancellationToken.None);

        Assert.DoesNotContain(lista, u => u.Id == IdAna);
    }

    [Fact]
    public async Task No_permite_eliminarse_a_si_mismo()
    {
        var error = await Assert.ThrowsAsync<DomainException>(() => EliminarAsync(IdAdmin));

        Assert.Equal("No puedes eliminar tu propio usuario.", error.Message);
        Assert.True(_admin.Activo);
        Assert.Empty(_usuarios.Desactivados);
        Assert.Equal(0, _unitOfWork.VecesGuardado);
    }

    [Fact]
    public async Task No_permite_eliminar_al_ultimo_administrador_activo()
    {
        _otroAdmin.Eliminar(IdAdmin, administradoresActivos: 2);
        _usuarioActual.IdUsuario = IdAna;

        var error = await Assert.ThrowsAsync<DomainException>(() => EliminarAsync(IdAdmin));

        Assert.Equal("Debe quedar al menos un Administrador activo.", error.Message);
        Assert.True(_admin.Activo);
        Assert.Equal(0, _unitOfWork.VecesGuardado);
    }

    [Fact]
    public async Task Un_usuario_que_no_existe_responde_no_encontrado()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => EliminarAsync(999));

        Assert.Empty(_auditorias.Registros);
        Assert.Equal(0, _unitOfWork.VecesGuardado);
    }

    [Fact]
    public async Task Un_usuario_ya_eliminado_responde_no_encontrado()
    {
        await EliminarAsync(IdAna);

        await Assert.ThrowsAsync<NoEncontradoException>(() => EliminarAsync(IdAna));

        Assert.Single(_auditorias.Registros);
        Assert.Equal(1, _unitOfWork.VecesGuardado);
    }

    [Fact]
    public async Task Sin_sesion_no_se_puede_eliminar()
    {
        _usuarioActual.IdUsuario = null;

        await Assert.ThrowsAsync<NoAutenticadoException>(() => EliminarAsync(IdAna));

        Assert.True(_ana.Activo);
    }
}
