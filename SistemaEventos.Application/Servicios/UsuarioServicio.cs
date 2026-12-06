
using Microsoft.AspNetCore.Identity;
using SistemaEventos.Application.DTOs;
using SistemaEventos.Application.Interfaces;
using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Application.Servicios
{
    public class UsuarioServicio : IUsuarioServicio
    {
        private readonly IUsuarioRepository _repository;
        private readonly IPasswordHasher<Usuario> _passwordHasher;

        public UsuarioServicio(
            IUsuarioRepository repository,
            IPasswordHasher<Usuario> passwordHasher)
        {
            _repository = repository;
            _passwordHasher = passwordHasher;
        }

        public async Task<List<UsuarioDto>> ObtenerTodosAsync()
        {
            var usuarios = await _repository.ObtenerTodosAsync();
            return usuarios.Select(MapearDto).ToList();
        }

        public async Task<UsuarioDto?> ObtenerPorIdAsync(int id)
        {
            var usuario = await _repository.ObtenerPorIdAsync(id);
            return usuario == null ? null : MapearDto(usuario);
        }

        public async Task<UsuarioDto?> RegistrarAsync(
            RegistroUsuarioDto registro)
        {
            if (registro.Contrasena != registro.ConfirmarContrasena ||
                registro.Contrasena.Length < 8)
                return null;

            var correo = registro.Correo.Trim().ToLowerInvariant();

            var existente = await _repository.ObtenerPorCorreoAsync(correo);

            if (existente != null)
                return null;

            var usuario = new Usuario
            {
                Nombre = registro.Nombre.Trim(),
                Apellido = registro.Apellido.Trim(),
                Correo = correo,
                Rol = "Cliente",
                Activo = true,
                FechaRegistro = DateTime.UtcNow
            };

            usuario.PasswordHash = _passwordHasher.HashPassword(
                usuario, registro.Contrasena);

            await _repository.AgregarAsync(usuario);

            return MapearDto(usuario);
        }

        public async Task<UsuarioDto?> CrearPorAdministradorAsync(
            CrearUsuarioAdminDto datos)
        {
            if (datos == null ||
                string.IsNullOrWhiteSpace(datos.Nombre) ||
                string.IsNullOrWhiteSpace(datos.Apellido) ||
                string.IsNullOrWhiteSpace(datos.Correo) ||
                string.IsNullOrWhiteSpace(datos.Contrasena) ||
                datos.Contrasena.Length < 8)
            {
                return null;
            }

            if (datos.Rol != "Administrador" && datos.Rol != "Cliente")
                return null;

            var correo = datos.Correo.Trim().ToLowerInvariant();

            var existente = await _repository.ObtenerPorCorreoAsync(correo);

            if (existente != null)
                return null;

            var usuario = new Usuario
            {
                Nombre = datos.Nombre.Trim(),
                Apellido = datos.Apellido.Trim(),
                Correo = correo,
                Rol = datos.Rol,
                Activo = true,
                FechaRegistro = DateTime.UtcNow
            };

            usuario.PasswordHash = _passwordHasher.HashPassword(
                usuario,
                datos.Contrasena);

            await _repository.AgregarAsync(usuario);

            return MapearDto(usuario);
        }

        public async Task<UsuarioDto?> ValidarCredencialesAsync(
            LoginDto login)
        {
            var correo = login.Correo.Trim().ToLowerInvariant();
            var usuario = await _repository.ObtenerPorCorreoAsync(correo);

            if (usuario == null || !usuario.Activo)
                return null;

            var resultado = _passwordHasher.VerifyHashedPassword(
                usuario,
                usuario.PasswordHash,
                login.Contrasena);

            if (resultado == PasswordVerificationResult.Failed)
                return null;

            if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
            {
                usuario.PasswordHash = _passwordHasher.HashPassword(
                    usuario, login.Contrasena);

                await _repository.ActualizarAsync(usuario);
            }

            return MapearDto(usuario);
        }

        public async Task<bool> ActualizarAsync(
            int id,
            ActualizarUsuarioDto datos)
        {
            var usuario = await _repository.ObtenerPorIdAsync(id);

            if (usuario == null)
                return false;

            var correo = datos.Correo.Trim().ToLowerInvariant();

            var existente = await _repository.ObtenerPorCorreoAsync(correo);

            if (existente != null && existente.Id != id)
                return false;

            usuario.Nombre = datos.Nombre.Trim();
            usuario.Apellido = datos.Apellido.Trim();
            usuario.Correo = correo;

            await _repository.ActualizarAsync(usuario);

            return true;
        }

        public async Task<bool> CambiarRolAsync(int id, string rol)
        {
            if (rol != "Administrador" && rol != "Cliente")
                return false;

            var usuario = await _repository.ObtenerPorIdAsync(id);

            if (usuario == null)
                return false;

            if (usuario.Rol == "Administrador" &&
                usuario.Activo &&
                rol == "Cliente")
            {
                var administradoresActivos =
                    (await _repository.ObtenerTodosAsync())
                    .Count(u => u.Rol == "Administrador" && u.Activo);

                if (administradoresActivos <= 1)
                    return false;
            }

            usuario.Rol = rol;

            await _repository.ActualizarAsync(usuario);

            return true;
        }

        public async Task<bool> CambiarEstadoAsync(int id)
        {
            var usuario = await _repository.ObtenerPorIdAsync(id);

            if (usuario == null)
                return false;

            var nuevoEstado = !usuario.Activo;

            if (usuario.Rol == "Administrador" &&
                usuario.Activo &&
                !nuevoEstado)
            {
                var administradoresActivos =
                    (await _repository.ObtenerTodosAsync())
                    .Count(u => u.Rol == "Administrador" && u.Activo);

                if (administradoresActivos <= 1)
                    return false;
            }

            usuario.Activo = nuevoEstado;

            await _repository.ActualizarAsync(usuario);

            return true;
        }

        public async Task<bool> EliminarAsync(int id)
        {
            var usuario = await _repository.ObtenerPorIdAsync(id);

            if (usuario == null)
                return false;

            if (usuario.Rol == "Administrador")
            {
                var administradoresActivos =
                    (await _repository.ObtenerTodosAsync())
                    .Count(u => u.Rol == "Administrador" && u.Activo);

                if (usuario.Activo && administradoresActivos <= 1)
                    return false;
            }

            if (await _repository.TieneComprasAsync(id))
                return false;

            await _repository.EliminarAsync(usuario);

            return true;
        }

        private static UsuarioDto MapearDto(Usuario usuario)
        {
            return new UsuarioDto
            {
                Id = usuario.Id,
                Nombre = usuario.Nombre,
                Apellido = usuario.Apellido,
                Correo = usuario.Correo,
                Rol = usuario.Rol,
                Activo = usuario.Activo,
                FechaRegistro = usuario.FechaRegistro
            };
        }
    }
}
