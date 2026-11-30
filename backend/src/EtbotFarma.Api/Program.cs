
using EtbotFarma.Api.Middleware;
using EtbotFarma.Api.Seguridad;
using EtbotFarma.Application;
using EtbotFarma.Application.Common.Interfaces;
using EtbotFarma.Infrastructure;
using EtbotFarma.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace EtbotFarma.Api;

/// <summary>
/// Punto de entrada de la API. Aquí empieza a ejecutarse el backend.
/// </summary>
public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Configuración local de cada integrante (cadena de conexión, contraseña del admin).
        // Este archivo NO se sube a GitHub.
        builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

        // ---------- 1. Registrar servicios ----------
        builder.Services
            .AddApplication()
            .AddInfrastructure(builder.Configuration);

        // Servicios de la capa Api
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICookieSesionService, CookieSesionService>();
        builder.Services.AddScoped<IUsuarioActual, UsuarioActual>();

        builder.Services.AddControllers();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddOpenApi();

        // ---------- 2. Configurar CORS ----------
        builder.Services.AddCors(opciones =>
        {
            opciones.AddPolicy("Frontend", politica =>
            {
                politica
                    .WithOrigins("https://etbotfarma-frontend.onrender.com")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });

        // ---------- 3. Autenticación con cookie ----------
        builder.Services
            .AddAuthentication(SesionAuthenticationHandler.Esquema)
            .AddScheme<AuthenticationSchemeOptions, SesionAuthenticationHandler>(
                SesionAuthenticationHandler.Esquema, null);

        // Todo está protegido por defecto.
        builder.Services.AddAuthorization(opciones =>
        {
            opciones.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        var app = builder.Build();

        // ---------- 4. Configurar el pipeline HTTP ----------
        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
        }
        else
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseMiddleware<SinCacheMiddleware>();

        // Permitir peticiones desde el frontend publicado.
        app.UseCors("Frontend");

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();

        // ---------- 5. Preparar la base de datos ----------
        try
        {
            await app.Services.InicializarBaseDatosAsync();
        }
        catch (Exception ex)
        {
            app.Logger.LogError(
                ex,
                "No se pudo conectar con la base de datos. Revisa la configuración."
            );
        }

        // ---------- 6. Iniciar la aplicación ----------
        await app.RunAsync();
    }
}
