# EtbotFarma.Sdk

SDK en C# para usar la API de ETBOTFARMA (inventario de farmacia) sin escribir peticiones HTTP a mano.

- Cubre los 28 endpoints de la API.
- Conserva la sesión (cookie `etbotfarma_sesion`) entre llamadas.
- Convierte los errores de la API en excepciones claras.
- No usa librerías externas: solo .NET 10.

## Instalación

Con el archivo `EtbotFarma.Sdk.1.0.0.nupkg` en una carpeta local (por ejemplo `./paquetes`):

```bash
dotnet new console -n PruebaSdk
cd PruebaSdk
dotnet add package EtbotFarma.Sdk --version 1.0.0 --source ../paquetes
```

O con una referencia directa al proyecto:

```bash
dotnet add reference ../backend/src/EtbotFarma.Sdk/EtbotFarma.Sdk.csproj
```

## Uso rápido

```csharp
using EtbotFarma.Sdk;
using EtbotFarma.Sdk.Excepciones;

using var cliente = new EtbotFarmaCliente("http://localhost:5080");

try
{
    var sesion = await cliente.Sesiones.IniciarSesionAsync("admin", "tu-contrasenia");
    Console.WriteLine($"Hola, {sesion.NombreCompleto} ({sesion.Rol})");

    var inventario = await cliente.Inventario.ConsultarAsync(termino: "paracetamol");
    foreach (var item in inventario)
    {
        Console.WriteLine($"{item.NombreComercial} lote {item.NumeroLote}: {item.Existencias} ({item.SemaforoCaducidad})");
    }

    await cliente.Sesiones.CerrarSesionAsync();
}
catch (SesionNoValidaException)
{
    Console.WriteLine("Usuario o contraseña incorrectos, o la sesión venció.");
}
catch (ValidacionApiException ex)
{
    foreach (var error in ex.Errores)
    {
        Console.WriteLine(error);
    }
}
```

La API usa una cookie de sesión `Secure`, así que fuera de `localhost` hay que usar `https`.

## Métodos disponibles

| Área | Propiedad | Métodos |
|---|---|---|
| Sistema | `Sistema` | `ObtenerEstadoAsync` |
| Sesión | `Sesiones` | `IniciarSesionAsync`, `ObtenerActualAsync`, `CerrarSesionAsync` |
| Inventario | `Inventario` | `ConsultarAsync`, `ConsultarAgotadosAsync`, `ObtenerResumenEliminacionAsync`, `EliminarMedicamentoAsync`, `EliminarLoteAsync`, `DarDeBajaLoteAsync` |
| Medicamentos | `Medicamentos` | `RegistrarAsync`, `ObtenerParaEditarAsync`, `EditarAsync`, `ConsultarStockMinimoAsync`, `ActualizarStockMinimoAsync` |
| Entradas de lote | `Lotes` | `BuscarMedicamentosActivosAsync`, `RegistrarEntradaAsync` |
| Salidas | `Salidas` | `BuscarMedicamentosAsync`, `ProponerAsync`, `RegistrarAsync` |
| Usuarios (Administrador) | `Usuarios` | `CrearAsync`, `ListarAsync`, `ObtenerAsync`, `ReasignarContraseniaAsync`, `EliminarAsync` |
| Bitácora (Administrador) | `Bitacora` | `ConsultarMovimientosAsync`, `ListarMedicamentosAsync`, `ExportarMovimientosAsync` |

## Errores

Todos heredan de `EtbotFarmaException`, que trae `CodigoEstado`, `Titulo`, `Message` y `CuerpoRespuesta`.

| Código HTTP | Excepción | Cuándo ocurre |
|---|---|---|
| 400 | `ValidacionApiException` | Datos inválidos. La lista `Errores` trae los mensajes. |
| 401 | `SesionNoValidaException` | Credenciales incorrectas o sin sesión. |
| 403 | `AccesoDenegadoApiException` | El rol no tiene permiso (por ejemplo, Empleado en usuarios). |
| 404 | `RecursoNoEncontradoException` | El registro no existe. |
| 422 | `ReglaDeNegocioException` | Se incumple una regla del negocio. |
| otro | `ErrorDelServidorException` | Error inesperado del servidor. |

## Compilar y generar el instalable

Desde la carpeta `backend`:

```bash
dotnet build EtbotFarma.slnx -c Release
dotnet pack src/EtbotFarma.Sdk/EtbotFarma.Sdk.csproj -c Release -o artifacts
```

El archivo `EtbotFarma.Sdk.1.0.0.nupkg` queda en `backend/artifacts`. El CI de GitHub también lo publica como artefacto en cada ejecución.

## Pruebas

```bash
dotnet test backend/tests/EtbotFarma.Sdk.Tests -c Release
```

Las pruebas unitarias no necesitan base de datos. Las de integración levantan la API completa contra MySQL y necesitan las variables `ConnectionStrings__EtbotFarma` y `AdministradorInicial__Contrasenia`.
