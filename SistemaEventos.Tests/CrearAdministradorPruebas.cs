using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using SistemaEventos.Domain.Entidades;
using SistemaEventos.Infrastructure.Datos;

namespace SistemaEventos.Tests
{
    public class CrearAdministradorPruebas
    {
        [Fact]
        public async Task SinConfiguracion_NoCreaUsuarios()
        {
            await using var contexto = CrearContexto();
            var hasher = new PasswordHasher<Usuario>();

            await CrearAdministrador.EjecutarAsync(
                contexto,
                hasher,
                CrearConfiguracion(),
                NullLogger.Instance);

            Assert.Empty(await contexto.Usuarios.ToListAsync());
        }

        [Fact]
        public async Task ConfiguracionIncompleta_NoCreaUsuarios()
        {
            await using var contexto = CrearContexto();
            var hasher = new PasswordHasher<Usuario>();

            await CrearAdministrador.EjecutarAsync(
                contexto,
                hasher,
                CrearConfiguracion(("AdminSeed:Correo", "admin.seed@prueba.local")),
                NullLogger.Instance);

            Assert.Empty(await contexto.Usuarios.ToListAsync());
        }

        [Fact]
        public async Task ConfiguracionInvalida_NoCreaUsuarios()
        {
            await using var contexto = CrearContexto();
            var hasher = new PasswordHasher<Usuario>();

            await CrearAdministrador.EjecutarAsync(
                contexto,
                hasher,
                CrearConfiguracion(
                    ("AdminSeed:Correo", "correo-invalido"),
                    ("AdminSeed:Contrasena", "Corta1*ab")),
                NullLogger.Instance);

            Assert.Empty(await contexto.Usuarios.ToListAsync());
        }

        [Fact]
        public async Task ConfiguracionCompleta_CreaAdministradorInicial()
        {
            await using var contexto = CrearContexto();
            var hasher = new PasswordHasher<Usuario>();

            await CrearAdministrador.EjecutarAsync(
                contexto,
                hasher,
                CrearConfiguracion(
                    ("AdminSeed:Correo", "admin.seed@prueba.local"),
                    ("AdminSeed:Contrasena", "ClaveSegura1")),
                NullLogger.Instance);

            var usuario = Assert.Single(await contexto.Usuarios.ToListAsync());
            Assert.Equal("admin.seed@prueba.local", usuario.Correo);
            Assert.Equal("Administrador", usuario.Rol);
            Assert.True(usuario.Activo);
            Assert.False(string.IsNullOrWhiteSpace(usuario.PasswordHash));
            Assert.Equal(
                PasswordVerificationResult.Success,
                hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, "ClaveSegura1"));
        }

        [Fact]
        public async Task EjecucionRepetida_NoSobrescribeUsuarioExistente()
        {
            await using var contexto = CrearContexto();
            var hasher = new PasswordHasher<Usuario>();
            var configuracion = CrearConfiguracion(
                ("AdminSeed:Correo", "admin.seed@prueba.local"),
                ("AdminSeed:Contrasena", "ClaveSegura1"));

            await CrearAdministrador.EjecutarAsync(contexto, hasher, configuracion, NullLogger.Instance);

            var original = await contexto.Usuarios.SingleAsync();
            var hashOriginal = original.PasswordHash;
            original.Nombre = "NombreOriginal";
            original.Rol = "Administrador";
            original.Activo = true;
            await contexto.SaveChangesAsync();

            var configuracionNueva = CrearConfiguracion(
                ("AdminSeed:Correo", "admin.seed@prueba.local"),
                ("AdminSeed:Contrasena", "OtraClaveSegura9"));

            await CrearAdministrador.EjecutarAsync(contexto, hasher, configuracionNueva, NullLogger.Instance);

            var actual = await contexto.Usuarios.SingleAsync();
            Assert.Equal(hashOriginal, actual.PasswordHash);
            Assert.Equal("NombreOriginal", actual.Nombre);
            Assert.Equal(
                PasswordVerificationResult.Failed,
                hasher.VerifyHashedPassword(actual, actual.PasswordHash, "OtraClaveSegura9"));
            Assert.Equal(
                PasswordVerificationResult.Success,
                hasher.VerifyHashedPassword(actual, actual.PasswordHash, "ClaveSegura1"));
        }

        private static ApplicationDbContext CrearContexto()
        {
            var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;

            return new ApplicationDbContext(opciones);
        }

        private static IConfiguration CrearConfiguracion(params (string Clave, string Valor)[] valores)
        {
            return new ConfiguracionMemoria(valores.ToDictionary(par => par.Clave, par => (string?)par.Valor));
        }

        private sealed class ConfiguracionMemoria : IConfiguration
        {
            private readonly IReadOnlyDictionary<string, string?> _valores;

            public ConfiguracionMemoria(IReadOnlyDictionary<string, string?> valores)
            {
                _valores = valores;
            }

            public string? this[string key]
            {
                get => _valores.TryGetValue(key, out var valor) ? valor : null;
                set => throw new NotSupportedException();
            }

            public IEnumerable<IConfigurationSection> GetChildren() => Array.Empty<IConfigurationSection>();

            public IChangeToken GetReloadToken() => new ChangeTokenNulo();

            public IConfigurationSection GetSection(string key) => new SeccionMemoria(key, this[key]);

            private sealed class SeccionMemoria(string key, string? value) : IConfigurationSection
            {
                public string? this[string key]
                {
                    get => null;
                    set => throw new NotSupportedException();
                }

                public string Key { get; } = key;
                public string Path { get; } = key;
                public string? Value { get; set; } = value;

                public IEnumerable<IConfigurationSection> GetChildren() => Array.Empty<IConfigurationSection>();
                public IChangeToken GetReloadToken() => new ChangeTokenNulo();
                public IConfigurationSection GetSection(string key) => new SeccionMemoria(key, null);
            }

            private sealed class ChangeTokenNulo : IChangeToken
            {
                public bool HasChanged => false;
                public bool ActiveChangeCallbacks => false;
                public IDisposable RegisterChangeCallback(Action<object?> callback, object? state) => new DisposableNulo();
            }

            private sealed class DisposableNulo : IDisposable
            {
                public void Dispose()
                {
                }
            }
        }
    }
}
