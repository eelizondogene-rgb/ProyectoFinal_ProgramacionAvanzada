using SistemaEventos.Application.DTOs;
using SistemaEventos.Application.Interfaces;
using SistemaEventos.Application.Servicios;
using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Tests
{
    public class CompraServicioPruebas
    {
        [Fact]
        public async Task ConfirmarAsync_AsientoVendido_Devuelve409SinGuardar()
        {
            var seleccion = new SeleccionAsientosServicioFalso(capacidad: 100);
            var compras = new CompraRepositoryFalso(vendidos: 1);
            var servicio = new CompraServicio(seleccion, compras);

            var respuesta = await servicio.ConfirmarAsync(
                new SeleccionAsientosDto
                {
                    EventoId = 1,
                    Posiciones = new List<string> { "1-1" }
                },
                usuarioId: 1);

            Assert.False(respuesta.EsCorrecto);
            Assert.Equal(409, respuesta.Codigo);
            Assert.Equal(CupoAsientos.MensajeAsientoOcupado, respuesta.Mensaje);
            Assert.Equal(0, compras.Guardados);
        }

        [Fact]
        public async Task ConfirmarAsync_PosicionFueraDeCupo_NoGuarda()
        {
            var seleccion = new SeleccionAsientosServicioFalso(capacidad: 80);
            var compras = new CompraRepositoryFalso(vendidos: 0);
            var servicio = new CompraServicio(seleccion, compras);

            var respuesta = await servicio.ConfirmarAsync(
                new SeleccionAsientosDto
                {
                    EventoId = 1,
                    Posiciones = new List<string> { "10-10" }
                },
                usuarioId: 1);

            Assert.False(respuesta.EsCorrecto);
            Assert.Equal(409, respuesta.Codigo);
            Assert.Equal(CupoAsientos.MensajeFueraDeCupo, respuesta.Mensaje);
            Assert.Equal(0, compras.Guardados);
        }

        [Fact]
        public async Task ConfirmarAsync_CapacidadAcumuladaInsuficiente_NoGuarda()
        {
            var seleccion = new SeleccionAsientosServicioFalso(capacidad: 80);
            var compras = new CompraRepositoryFalso(vendidos: 80);
            var servicio = new CompraServicio(seleccion, compras);

            var respuesta = await servicio.ConfirmarAsync(
                new SeleccionAsientosDto
                {
                    EventoId = 1,
                    Posiciones = new List<string> { "1-2" }
                },
                usuarioId: 1);

            Assert.False(respuesta.EsCorrecto);
            Assert.Equal(409, respuesta.Codigo);
            Assert.Equal(CupoAsientos.MensajeCapacidadInsuficiente, respuesta.Mensaje);
            Assert.Equal(0, compras.Guardados);
            Assert.Equal(80, compras.Vendidos.Count);
        }

        [Fact]
        public async Task ConfirmarAsync_LimiteExactoDeCapacidad_IntentaGuardar()
        {
            var seleccion = new SeleccionAsientosServicioFalso(capacidad: 80);
            var compras = new CompraRepositoryFalso(vendidos: 79);
            var servicio = new CompraServicio(seleccion, compras);

            var respuesta = await servicio.ConfirmarAsync(
                new SeleccionAsientosDto
                {
                    EventoId = 1,
                    Posiciones = new List<string> { "8-10" }
                },
                usuarioId: 1);

            Assert.True(respuesta.EsCorrecto);
            Assert.Equal(1, compras.Guardados);
            Assert.Equal(79, compras.Vendidos.Count);
        }

        private sealed class SeleccionAsientosServicioFalso : ISeleccionAsientosServicio
        {
            private readonly int _capacidad;

            public SeleccionAsientosServicioFalso(int capacidad)
            {
                _capacidad = capacidad;
            }
            public Task<Respuesta<MapaAsientosDto>> ObtenerMapaAsync(
                int eventoId,
                IReadOnlyCollection<string>? posiciones,
                CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException(
                    "Esta prueba no debe consultar el mapa.");
            }

            public Task<Respuesta<ResumenSeleccionDto>> ResumirSeleccionAsync(
                SeleccionAsientosDto seleccion,
                CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new Respuesta<ResumenSeleccionDto>
                {
                    Dato = new ResumenSeleccionDto
                    {
                        EventoId = seleccion.EventoId,
                        Nombre = "Evento de prueba",
                        PrecioEntrada = 15000,
                        Capacidad = _capacidad,
                        Cantidad = seleccion.Posiciones.Count,
                        Total = 15000,
                        Posiciones = seleccion.Posiciones.ToList()
                    }
                });
            }
        }

        private sealed class CompraRepositoryFalso : ICompraRepository
        {
            public CompraRepositoryFalso(int vendidos)
            {
                Vendidos = Enumerable.Range(1, vendidos)
                    .Select(indice => new Asiento
                    {
                        Id = indice,
                        Fila = ((indice - 1) / 10) + 1,
                        Columna = ((indice - 1) % 10) + 1
                    })
                    .ToList();
            }

            public int Guardados { get; private set; }

            public List<Asiento> Vendidos { get; }

            public Task<List<Asiento>> ObtenerAsientosVendidosAsync(
                int eventoId,
                CancellationToken cancellationToken = default)
            {
                foreach (var asiento in Vendidos)
                {
                    asiento.EventoId = eventoId;
                }

                return Task.FromResult(Vendidos);
            }

            public Task<ResultadoGuardadoCompra> GuardarCompraAsync(
                Compra compra,
                CancellationToken cancellationToken = default)
            {
                Guardados++;
                compra.Id = 20;
                return Task.FromResult(ResultadoGuardadoCompra.Exito(compra));
            }
        }
    }
}
