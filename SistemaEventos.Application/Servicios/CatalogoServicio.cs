using AutoMapper;
using SistemaEventos.Application.DTOs;
using SistemaEventos.Application.Interfaces;

namespace SistemaEventos.Application.Servicios
{
    public class CatalogoServicio : ICatalogoServicio
    {
        private readonly ICatalogoRepository _repositorio;
        private readonly IMapper _mapper;

        public CatalogoServicio(ICatalogoRepository repositorio, IMapper mapper)
        {
            _repositorio = repositorio;
            _mapper = mapper;
        }

        public async Task<List<EventoPublicoDto>> ObtenerProximosAsync(CancellationToken cancellationToken = default)
        {
            var eventos = await _repositorio.ObtenerProximosAsync(DateTime.Now, cancellationToken);
            var eventosDto = _mapper.Map<List<EventoPublicoDto>>(eventos);
            if (eventosDto.Count == 0) return eventosDto;

            var vendidos = await _repositorio.ContarBoletosVendidosAsync(eventosDto.Select(e => e.Id).ToList(), cancellationToken);
            foreach (var evento in eventosDto)
                evento.BoletosVendidos = vendidos.GetValueOrDefault(evento.Id);

            return eventosDto;
        }

        public async Task<EventoPublicoDto?> ObtenerDetalleAsync(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0) return null;
            var evento = await _repositorio.ObtenerDetalleAsync(id, cancellationToken);
            if (evento is null) return null;

            var eventoDto = _mapper.Map<EventoPublicoDto>(evento);
            var vendidos = await _repositorio.ContarBoletosVendidosAsync(new List<int> { id }, cancellationToken);
            eventoDto.BoletosVendidos = vendidos.GetValueOrDefault(id);
            return eventoDto;
        }

        public async Task<List<MiBoletoDto>> ObtenerMisBoletosAsync(int usuarioId, CancellationToken cancellationToken = default)
        {
            if (usuarioId <= 0) return new List<MiBoletoDto>();
            var boletos = await _repositorio.ObtenerMisBoletosAsync(usuarioId, cancellationToken);
            return _mapper.Map<List<MiBoletoDto>>(boletos);
        }
    }
}
