using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Application.Interfaces
{
    public interface ICatalogoRepository
    {
        Task<List<Evento>> ObtenerProximosAsync(DateTime fecha, CancellationToken cancellationToken = default);
        Task<Evento?> ObtenerDetalleAsync(int id, CancellationToken cancellationToken = default);
        Task<Dictionary<int, int>> ContarBoletosVendidosAsync(List<int> eventoIds, CancellationToken cancellationToken = default);
        Task<List<Boleto>> ObtenerMisBoletosAsync(int usuarioId, CancellationToken cancellationToken = default);
    }
}
