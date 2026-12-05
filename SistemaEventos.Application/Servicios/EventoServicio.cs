using SistemaEventos.Application.DTOs;
using SistemaEventos.Application.Interfaces;
using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Application.Servicios
{
    public class EventoServicio : IEventoServicio
    {
        private readonly IEventoRepository _eventoRepository;
        private readonly AutoMapper.IMapper _mapper;

        public EventoServicio(IEventoRepository eventoRepository, AutoMapper.IMapper mapper)
        {
            _eventoRepository = eventoRepository;
            _mapper = mapper;
        }

        public async Task<List<EventoDto>> ObtenerEventosAsync(CancellationToken cancellationToken = default)
        {
            var eventos = await _eventoRepository.GetAllEventosAsync(cancellationToken);
            return _mapper.Map<List<EventoDto>>(eventos);
        }

        public async Task<EventoDto?> ObtenerEventoPorIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var evento = await _eventoRepository.GetEventoByIdAsync(id, cancellationToken);
            return _mapper.Map<EventoDto?>(evento);
        }

        public async Task<Respuesta<EventoDto>> CrearEventoAsync(EventoDto evento, CancellationToken cancellationToken = default)
        {
            var respuesta = new Respuesta<EventoDto>();
            if (evento is null) return Error("Los datos del evento son obligatorios.");
            var eventoEntity = _mapper.Map<Evento>(evento);
            eventoEntity.FechaCreacion = DateTime.Now;

            var error = Validar(eventoEntity);
            if (error is not null)
            {
                return Error(error);
            }

            if (!await _eventoRepository.CreateEventoAsync(eventoEntity, cancellationToken))
            {
                respuesta.EsCorrecto = false;
                respuesta.Mensaje = "No se pudo crear el evento.";
                respuesta.Codigo = 500;
                return respuesta;
            }

            respuesta.Dato = _mapper.Map<EventoDto>(eventoEntity);
            return respuesta;
        }

        public async Task<Respuesta<EventoDto>> ActualizarEventoAsync(EventoDto evento, CancellationToken cancellationToken = default)
        {
            var respuesta = new Respuesta<EventoDto>();
            if (evento is null) return Error("Los datos del evento son obligatorios.");
            var eventoEntity = _mapper.Map<Evento>(evento);
            var existente = await _eventoRepository.GetEventoByIdAsync(evento.Id, cancellationToken);
            if (existente is null) return Error("El evento no existe.", 404);
            eventoEntity.FechaCreacion = existente.FechaCreacion;

            var error = Validar(eventoEntity);
            if (error is not null)
            {
                return Error(error);
            }

            var resultado = await _eventoRepository.UpdateEventoAsync(eventoEntity, cancellationToken);

            switch (resultado.Estado)
            {
                case EstadoActualizacionEvento.Actualizado:
                    respuesta.Dato = _mapper.Map<EventoDto>(resultado.Evento ?? eventoEntity);
                    return respuesta;

                case EstadoActualizacionEvento.NoEncontrado:
                    return Error("El evento no existe.", 404);

                case EstadoActualizacionEvento.CapacidadIncompatibleConVentas:
                    return Error(
                        $"La capacidad no puede ser menor que {resultado.CapacidadMinimaRequerida} porque hay asientos vendidos hasta esa posición.",
                        409);

                default:
                    return Error("No se pudo actualizar el evento.", 500);
            }
        }

        public async Task<Respuesta<EventoDto>> EliminarEventoAsync(int id, CancellationToken cancellationToken = default)
        {
            var respuesta = new Respuesta<EventoDto>();
            if (id <= 0) return Error("El identificador del evento no es válido.");
            if (await _eventoRepository.GetEventoByIdAsync(id, cancellationToken) is null)
                return Error("El evento no existe.", 404);
            if (await _eventoRepository.TieneComprasAsync(id, cancellationToken))
                return Error("No se puede eliminar un evento que tiene compras asociadas.", 409);

            if (!await _eventoRepository.DeleteEventoAsync(id, cancellationToken))
            {
                return Error("No se pudo eliminar el evento.", 500);
            }

            return respuesta;
        }

        private static string? Validar(Evento evento)
        {
            if (!evento.ValidarReglaNegocioFechaFutura()) return "La fecha del evento debe ser futura.";
            if (!evento.ValidarReglaNegocioCapacidad()) return "La capacidad debe estar entre 1 y 100 asientos.";
            if (!evento.ValidarReglaNegocioPrecio()) return "El precio no puede ser negativo.";
            if (string.IsNullOrWhiteSpace(evento.BannerUrl)) return "El banner es obligatorio.";
            return null;
        }

        private static Respuesta<EventoDto> Error(string mensaje, int codigo = 400)
        {
            return new Respuesta<EventoDto>
            {
                EsCorrecto = false,
                Mensaje = mensaje,
                Codigo = codigo
            };
        }

    }
}