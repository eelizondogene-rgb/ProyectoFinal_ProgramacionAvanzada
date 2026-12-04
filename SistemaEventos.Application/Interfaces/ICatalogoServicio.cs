using SistemaEventos.Application.DTOs;

namespace SistemaEventos.Application.Interfaces
{
    public interface ICatalogoServicio
    {
        Task<List<EventoPublicoDto>> ObtenerProximosAsync(CancellationToken cancellationToken = default);
        Task<EventoPublicoDto?> ObtenerDetalleAsync(int id, CancellationToken cancellationToken = default);
        Task<List<MiBoletoDto>> ObtenerMisBoletosAsync(int usuarioId, CancellationToken cancellationToken = default);
    }
}
