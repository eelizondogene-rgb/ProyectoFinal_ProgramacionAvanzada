using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SistemaEventos.Domain.Entidades;
using SistemaEventos.Infrastructure.Datos;

namespace SistemaEventos
{
    public static class CrearAdministrador
    {
        public const string ClaveCorreo = "AdminSeed:Correo";
        public const string ClaveContrasena = "AdminSeed:Contrasena";
        public const int LongitudMinimaContrasena = 8;

        public static async Task EjecutarAsync(
            ApplicationDbContext context,
            IPasswordHasher<Usuario> passwordHasher,
            IConfiguration configuration,
            ILogger? logger = null,
            CancellationToken cancellationToken = default)
        {
            var correoConfigurado = configuration[ClaveCorreo];
            var contrasenaConfigurada = configuration[ClaveContrasena];

            if (string.IsNullOrWhiteSpace(correoConfigurado)
                && string.IsNullOrWhiteSpace(contrasenaConfigurada))
            {
                logger?.LogInformation(
                    "Seed de administrador omitido: no hay configuración {ClaveCorreo}/{ClaveContrasena}.",
                    ClaveCorreo,
                    ClaveContrasena);
                return;
            }

            if (string.IsNullOrWhiteSpace(correoConfigurado)
                || string.IsNullOrWhiteSpace(contrasenaConfigurada))
            {
                logger?.LogWarning(
                    "Seed de administrador omitido: configuración incompleta. Defina {ClaveCorreo} y {ClaveContrasena}.",
                    ClaveCorreo,
                    ClaveContrasena);
                return;
            }

            var correo = correoConfigurado.Trim().ToLowerInvariant();
            var contrasena = contrasenaConfigurada;

            if (!EsCorreoValido(correo))
            {
                logger?.LogWarning(
                    "Seed de administrador omitido: el correo configurado en {ClaveCorreo} no es válido.",
                    ClaveCorreo);
                return;
            }

            if (contrasena.Length < LongitudMinimaContrasena)
            {
                logger?.LogWarning(
                    "Seed de administrador omitido: la contraseña configurada debe tener al menos {Minimo} caracteres.",
                    LongitudMinimaContrasena);
                return;
            }

            var existente = await context.Usuarios
                .FirstOrDefaultAsync(u => u.Correo == correo, cancellationToken);

            if (existente != null)
            {
                logger?.LogInformation(
                    "Seed de administrador omitido: ya existe un usuario con el correo configurado.");
                return;
            }

            var administrador = new Usuario
            {
                Nombre = "Administrador",
                Apellido = "Sistema",
                Correo = correo,
                Rol = "Administrador",
                Activo = true,
                FechaRegistro = DateTime.UtcNow
            };

            administrador.PasswordHash = passwordHasher.HashPassword(
                administrador,
                contrasena);

            context.Usuarios.Add(administrador);
            await context.SaveChangesAsync(cancellationToken);

            logger?.LogInformation("Administrador inicial creado correctamente.");
        }

        private static bool EsCorreoValido(string correo)
        {
            try
            {
                _ = new MailAddress(correo);
                return correo.Contains('@');
            }
            catch
            {
                return false;
            }
        }
    }
}
