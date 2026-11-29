using EtbotFarma.Api;
using EtbotFarma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EtbotFarma.Sdk.Tests.Integracion;

public sealed class ApiParaSdk : WebApplicationFactory<Program>, IAsyncLifetime
{
    public async Task InitializeAsync() => await Services.InicializarBaseDatosAsync();

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    public EtbotFarmaCliente CrearCliente() =>
        new(CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true
        }));
}
