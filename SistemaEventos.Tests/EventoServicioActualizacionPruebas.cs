using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using SistemaEventos.Application.DTOs;
using SistemaEventos.Application.Interfaces;
using SistemaEventos.Application.Mapping;
using SistemaEventos.Application.Servicios;
using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Tests
{
    public class EventoServicioActualizacionPruebas
    {
        [Fact]
        public async Task Actualizar_CapacidadMenorQueVentas_RechazaSinPersistirContratoAjax()
        {
            var repo = new EventoRepositoryFalso(
                ResultadoActualizacionEvento.CapacidadIncompatible(80));
            var servicio = CrearServicio(repo);

            var respuesta = await servicio.ActualizarEventoAsync(CrearDto(capacidad: 79));

            Assert.False(respuesta.EsCorrecto);
            Assert.Equal(409, respuesta.Codigo);
            Assert.Contains("80", respuesta.Mensaje);
            Assert.False(repo.PersistioCambios);
        }

        [Fact]
        public async Task Actualizar_CapacidadExactaPermitida_Exito()
        {
            var evento = CrearEntidad(capacidad: 80);
            var repo = new EventoRepositoryFalso(
                ResultadoActualizacionEvento.Actualizado(evento));
            var servicio = CrearServicio(repo);

            var respuesta = await servicio.ActualizarEventoAsync(CrearDto(capacidad: 80));

            Assert.True(respuesta.EsCorrecto);
            Assert.NotNull(respuesta.Dato);
            Assert.Equal(80, respuesta.Dato!.Capacidad);
            Assert.True(repo.PersistioCambios);
        }

        private static EventoServicio CrearServicio(IEventoRepository repo)
        {
            var configuracion = new MapperConfiguration(
                cfg => cfg.AddProfile<MapeoClases>(),
                NullLoggerFactory.Instance);

            return new EventoServicio(repo, configuracion.CreateMapper());
        }

        private static EventoDto CrearDto(int capacidad)
        {
            return new EventoDto
            {
                Id = 1,
                Nombre = "Concierto",
                Descripcion = "Prueba",
                Lugar = "Estadio",
                FechaEvento = DateTime.Now.AddDays(10),
                Capacidad = capacidad,
                PrecioEntrada = 1000,
                BannerUrl = "https://prueba.local/banner"
            };
        }

        private static Evento CrearEntidad(int capacidad)
        {
            return new Evento
            {
                Id = 1,
                Nombre = "Concierto",
                Descripcion = "Prueba",
                Lugar = "Estadio",
                FechaEvento = DateTime.Now.AddDays(10),
                Capacidad = capacidad,
                PrecioEntrada = 1000,
                BannerUrl = "https://prueba.local/banner",
                FechaCreacion = DateTime.Now.AddDays(-1)
            };
        }

        private sealed class EventoRepositoryFalso : IEventoRepository
        {
            private readonly ResultadoActualizacionEvento _resultadoUpdate;

            public EventoRepositoryFalso(ResultadoActualizacionEvento resultadoUpdate)
            {
                _resultadoUpdate = resultadoUpdate;
            }

            public bool PersistioCambios =>
                _resultadoUpdate.Estado == EstadoActualizacionEvento.Actualizado;

            public Task<bool> CreateEventoAsync(Evento evento, CancellationToken cancellationToken = default)
                => Task.FromResult(true);

            public Task<bool> DeleteEventoAsync(int id, CancellationToken cancellationToken = default)
                => Task.FromResult(true);

            public Task<List<Evento>> GetAllEventosAsync(CancellationToken cancellationToken = default)
                => Task.FromResult(new List<Evento>());

            public Task<Evento?> GetEventoByIdAsync(int id, CancellationToken cancellationToken = default)
                => Task.FromResult<Evento?>(CrearEntidad(100));

            public Task<bool> TieneComprasAsync(int eventoId, CancellationToken cancellationToken = default)
                => Task.FromResult(false);

            public Task<ResultadoActualizacionEvento> UpdateEventoAsync(
                Evento evento,
                CancellationToken cancellationToken = default)
                => Task.FromResult(_resultadoUpdate);
        }
    }
}
