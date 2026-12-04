using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using SistemaEventos.Application.DTOs;
using SistemaEventos.Application.Interfaces;
using SistemaEventos.Application.Mapping;
using SistemaEventos.Application.Servicios;
using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Tests
{
    public class CatalogoServicioPruebas
    {
        private static CatalogoServicio CrearServicio(CatalogoRepositoryFalso repo)
        {
            var configuracion = new MapperConfiguration(cfg => cfg.AddProfile<MapeoCatalogo>(), NullLoggerFactory.Instance);
            configuracion.AssertConfigurationIsValid();
            return new CatalogoServicio(repo, configuracion.CreateMapper());
        }

        [Theory]
        [InlineData(10, 4, 6, false)]
        [InlineData(10, 10, 0, true)]
        [InlineData(10, 12, 0, true)]
        public void Evento_CalculaDisponibilidad(int capacidad, int vendidos, int libres, bool agotado)
        {
            var evento = new EventoPublicoDto { Capacidad = capacidad, BoletosVendidos = vendidos };
            Assert.Equal(libres, evento.AsientosDisponibles);
            Assert.Equal(agotado, evento.Agotado);
        }

        [Fact]
        public async Task Proximos_MapeaEventoYDisponibilidad()
        {
            var repo = new CatalogoRepositoryFalso();
            var evento = Assert.Single(await CrearServicio(repo).ObtenerProximosAsync());
            Assert.Equal("Concierto", evento.Nombre);
            Assert.Equal(6, evento.AsientosDisponibles);
        }

        [Fact]
        public async Task MisBoletos_MapeaEventoYAsiento()
        {
            var repo = new CatalogoRepositoryFalso();
            var boleto = Assert.Single(await CrearServicio(repo).ObtenerMisBoletosAsync(27));
            Assert.Equal<int?>(27, repo.UltimoUsuario);
            Assert.Equal("Concierto", boleto.NombreEvento);
            Assert.Equal("B5", boleto.Asiento);
        }

        [Fact]
        public async Task MisBoletos_IdentificadorInvalido_NoConsulta()
        {
            var repo = new CatalogoRepositoryFalso();
            Assert.Empty(await CrearServicio(repo).ObtenerMisBoletosAsync(0));
            Assert.Null(repo.UltimoUsuario);
        }

        [Fact]
        public async Task Detalle_IdentificadorInvalido_DevuelveNulo()
        {
            Assert.Null(await CrearServicio(new CatalogoRepositoryFalso()).ObtenerDetalleAsync(0));
        }

        [Fact]
        public async Task Detalle_EventoExistente_DevuelveDisponibilidad()
        {
            var evento = await CrearServicio(new CatalogoRepositoryFalso()).ObtenerDetalleAsync(1);
            Assert.NotNull(evento);
            Assert.Equal(6, evento.AsientosDisponibles);
        }

        private sealed class CatalogoRepositoryFalso : ICatalogoRepository
        {
            private readonly Evento _evento = new() { Id = 1, Nombre = "Concierto", Capacidad = 10, FechaEvento = DateTime.Now.AddDays(5) };
            public int? UltimoUsuario { get; private set; }
            public Task<List<Evento>> ObtenerProximosAsync(DateTime fecha, CancellationToken cancellationToken = default)
                => Task.FromResult(new List<Evento> { _evento });
            public Task<Evento?> ObtenerDetalleAsync(int id, CancellationToken cancellationToken = default)
                => Task.FromResult<Evento?>(id == 1 ? _evento : null);
            public Task<Dictionary<int, int>> ContarBoletosVendidosAsync(List<int> eventoIds, CancellationToken cancellationToken = default)
                => Task.FromResult(new Dictionary<int, int> { [1] = 4 });
            public Task<List<Boleto>> ObtenerMisBoletosAsync(int usuarioId, CancellationToken cancellationToken = default)
            {
                UltimoUsuario = usuarioId;
                return Task.FromResult(new List<Boleto> { new() { Id = 1, EventoId = 1, CompraId = 2,
                    Compra = new Compra { UsuarioId = usuarioId, Evento = _evento }, Asiento = new Asiento { Fila = 2, Columna = 5 } } });
            }
        }
    }
}
