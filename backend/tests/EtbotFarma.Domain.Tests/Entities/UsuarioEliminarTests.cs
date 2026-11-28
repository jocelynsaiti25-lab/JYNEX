using EtbotFarma.Domain.Common;
using EtbotFarma.Domain.Entities;

namespace EtbotFarma.Domain.Tests.Entities;

public class UsuarioEliminarTests
{
    private static Usuario Crear(int id, int idRol, bool activo = true)
    {
        var rol = Rol.Reconstruir(idRol, idRol == Rol.Administrador ? "Administrador" : "Empleado");
        return Usuario.Reconstruir(id, "Ana", "López", $"ana{id}", $"ana{id}@etbotfarma.com", "hash", "5512345678",
            rol, activo, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Eliminar_un_empleado_lo_deja_inactivo()
    {
        var empleado = Crear(7, Rol.Empleado);

        empleado.Eliminar(idQuienElimina: 1, administradoresActivos: 1);

        Assert.False(empleado.Activo);
        Assert.False(empleado.PuedeIniciarSesion());
    }

    [Fact]
    public void No_se_puede_eliminar_a_si_mismo()
    {
        var administrador = Crear(1, Rol.Administrador);

        var error = Assert.Throws<DomainException>(() => administrador.Eliminar(idQuienElimina: 1, administradoresActivos: 2));

        Assert.Equal("No puedes eliminar tu propio usuario.", error.Message);
        Assert.True(administrador.Activo);
    }

    [Fact]
    public void No_se_puede_eliminar_al_ultimo_administrador_activo()
    {
        var administrador = Crear(2, Rol.Administrador);

        var error = Assert.Throws<DomainException>(() => administrador.Eliminar(idQuienElimina: 1, administradoresActivos: 1));

        Assert.Equal("Debe quedar al menos un Administrador activo.", error.Message);
        Assert.True(administrador.Activo);
    }

    [Fact]
    public void Se_puede_eliminar_a_un_administrador_si_queda_otro_activo()
    {
        var administrador = Crear(2, Rol.Administrador);

        administrador.Eliminar(idQuienElimina: 1, administradoresActivos: 2);

        Assert.False(administrador.Activo);
    }

    [Fact]
    public void Una_cuenta_ya_eliminada_no_se_vuelve_a_eliminar()
    {
        var empleado = Crear(7, Rol.Empleado, activo: false);

        var error = Assert.Throws<DomainException>(() => empleado.Eliminar(idQuienElimina: 1, administradoresActivos: 1));

        Assert.Equal("La cuenta ya está eliminada.", error.Message);
    }
}
