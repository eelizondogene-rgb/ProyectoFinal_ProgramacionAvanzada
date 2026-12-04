using SistemaEventos.Application.DTOs;
using SistemaEventos.Application.Interfaces;
using SistemaEventos.Application.Servicios;
using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Tests
{
    public class SeleccionAsientosServicioPruebas
    {
        [Fact]
        public async Task ResumirSeleccionAsync_PosicionFueraDeCupo_RechazaJ10()
        {
            var servicio = CrearServicio(capacidad: 80, vendidos: 0);

            var respuesta = await servicio.ResumirSeleccionAsync(Seleccion("10-10"));

            Assert.False(respuesta.EsCorrecto);
            Assert.Equal(409, respuesta.Codigo);
            Assert.Equal(CupoAsientos.MensajeFueraDeCupo, respuesta.Mensaje);
        }

        [Fact]
        public async Task ResumirSeleccionAsync_CapacidadAcumuladaInsuficiente_Rechaza()
        {
            var servicio = CrearServicio(capacidad: 80, vendidos: 79);

            var respuesta = await servicio.ResumirSeleccionAsync(Seleccion("1-2", "1-3"));

            Assert.False(respuesta.EsCorrecto);
            Assert.Equal(CupoAsientos.MensajeCapacidadInsuficiente, respuesta.Mensaje);
        }

        [Fact]
        public async Task ResumirSeleccionAsync_LimiteExacto_AceptaElAsiento80()
        {
            var servicio = CrearServicio(capacidad: 80, vendidos: 79);

            var respuesta = await servicio.ResumirSeleccionAsync(Seleccion("8-10"));

            Assert.True(respuesta.EsCorrecto);
            Assert.NotNull(respuesta.Dato);
            Assert.Equal(80, respuesta.Dato.Capacidad);
            Assert.Equal(new List<string> { "8-10" }, respuesta.Dato.Posiciones);
        }

        [Fact]
        public async Task ObtenerMapaAsync_Capacidad80_MantieneCuadriculaYCupo()
        {
            var servicio = CrearServicio(capacidad: 80, vendidos: 0);

            var respuesta = await servicio.ObtenerMapaAsync(1, posiciones: null);

            Assert.True(respuesta.EsCorrecto);
            Assert.NotNull(respuesta.Dato);
            Assert.Equal(100, respuesta.Dato.Asientos.Count);
            Assert.True(Buscar(respuesta.Dato, 8, 10).Habilitado);
            Assert.False(Buscar(respuesta.Dato, 9, 1).Habilitado);
            Assert.False(Buscar(respuesta.Dato, 10, 10).Habilitado);
        }

        [Fact]
        public async Task ObtenerMapaAsync_CapacidadReducida_ConservaElAsientoVendido()
        {
            var servicio = CrearServicio(capacidad: 50, vendidos: 60);

            var respuesta = await servicio.ObtenerMapaAsync(1, posiciones: null);
            var vendidoFueraDeCupo = Buscar(respuesta.Dato!, 6, 10);

            Assert.True(vendidoFueraDeCupo.Ocupado);
            Assert.False(vendidoFueraDeCupo.Habilitado);
            Assert.Equal(60, servicio.Vendidos.Count);
        }

        private static SeleccionAsientosServicioPrueba CrearServicio(int capacidad, int vendidos)
        {
            return new SeleccionAsientosServicioPrueba(capacidad, vendidos);
        }

        private static SeleccionAsientosDto Seleccion(params string[] posiciones)
        {
            return new SeleccionAsientosDto
            {
                EventoId = 1,
                Posiciones = posiciones.ToList()
            };
        }

        private static AsientoDisponibleDto Buscar(MapaAsientosDto mapa, int fila, int columna)
        {
            return mapa.Asientos.Single(asiento => asiento.Fila == fila && asiento.Columna == columna);
        }

        private sealed class SeleccionAsientosServicioPrueba
        {
            private readonly SeleccionAsientosServicio _servicio;

            public SeleccionAsientosServicioPrueba(int capacidad, int vendidos)
            {
                Vendidos = Enumerable.Range(1, vendidos)
                    .Select(indice => new Asiento
                    {
                        Id = indice,
                        EventoId = 1,
                        Fila = ((indice - 1) / 10) + 1,
                        Columna = ((indice - 1) % 10) + 1
                    })
                    .ToList();

                _servicio = new SeleccionAsientosServicio(
                    new EventoServicioFalso(capacidad),
                    new CompraRepositoryFalso(Vendidos));
            }

            public List<Asiento> Vendidos { get; }

            public Task<Respuesta<ResumenSeleccionDto>> ResumirSeleccionAsync(SeleccionAsientosDto seleccion)
            {
                return _servicio.ResumirSeleccionAsync(seleccion);
            }

            public Task<Respuesta<MapaAsientosDto>> ObtenerMapaAsync(
                int eventoId,
                IReadOnlyCollection<string>? posiciones)
            {
                return _servicio.ObtenerMapaAsync(eventoId, posiciones);
            }
        }

        private sealed class EventoServicioFalso : IEventoServicio
        {
            private readonly int _capacidad;

            public EventoServicioFalso(int capacidad)
            {
                _capacidad = capacidad;
            }

            public Task<EventoDto?> ObtenerEventoPorIdAsync(
                int id,
                CancellationToken cancellationToken = default)
            {
                return Task.FromResult<EventoDto?>(new EventoDto
                {
                    Id = id,
                    Nombre = "Evento de prueba",
                    Capacidad = _capacidad,
                    PrecioEntrada = 15000
                });
            }

            public Task<List<EventoDto>> ObtenerEventosAsync(CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            public Task<Respuesta<EventoDto>> CrearEventoAsync(
                EventoDto evento,
                CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            public Task<Respuesta<EventoDto>> ActualizarEventoAsync(
                EventoDto evento,
                CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            public Task<Respuesta<EventoDto>> EliminarEventoAsync(
                int id,
                CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }
        }

        private sealed class CompraRepositoryFalso : ICompraRepository
        {
            private readonly List<Asiento> _vendidos;

            public CompraRepositoryFalso(List<Asiento> vendidos)
            {
                _vendidos = vendidos;
            }

            public Task<List<Asiento>> ObtenerAsientosVendidosAsync(
                int eventoId,
                CancellationToken cancellationToken = default)
            {
                return Task.FromResult(_vendidos);
            }

            public Task<ResultadoGuardadoCompra> GuardarCompraAsync(
                Compra compra,
                CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException("El resumen no debe guardar la compra.");
            }
        }
    }
}
