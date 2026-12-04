using Microsoft.EntityFrameworkCore;
using SistemaEventos.Application.Interfaces;
using SistemaEventos.Domain.Entidades;
using SistemaEventos.Infrastructure.Datos;

namespace SistemaEventos.Infrastructure.Repositorios
{
    public class CatalogoRepository : ICatalogoRepository
    {
        private readonly ApplicationDbContext _context;

        public CatalogoRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public Task<List<Evento>> ObtenerProximosAsync(DateTime fecha, CancellationToken cancellationToken = default)
        {
            return _context.Eventos.AsNoTracking()
                .Where(e => e.FechaEvento > fecha)
                .OrderBy(e => e.FechaEvento).ThenBy(e => e.Id)
                .ToListAsync(cancellationToken);
        }

        public Task<Evento?> ObtenerDetalleAsync(int id, CancellationToken cancellationToken = default)
        {
            return _context.Eventos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        }

        public Task<Dictionary<int, int>> ContarBoletosVendidosAsync(List<int> eventoIds, CancellationToken cancellationToken = default)
        {
            return _context.Boletos.AsNoTracking()
                .Where(b => eventoIds.Contains(b.EventoId))
                .GroupBy(b => b.EventoId)
                .Select(g => new { EventoId = g.Key, Cantidad = g.Count() })
                .ToDictionaryAsync(g => g.EventoId, g => g.Cantidad, cancellationToken);
        }

        public Task<List<Boleto>> ObtenerMisBoletosAsync(int usuarioId, CancellationToken cancellationToken = default)
        {
            return _context.Boletos.AsNoTracking()
                .Include(b => b.Compra).ThenInclude(c => c.Evento)
                .Include(b => b.Asiento)
                .Where(b => b.Compra.UsuarioId == usuarioId)
                .OrderByDescending(b => b.Compra.Evento.FechaEvento)
                .ThenByDescending(b => b.CompraId).ThenBy(b => b.Asiento.Fila).ThenBy(b => b.Asiento.Columna)
                .ToListAsync(cancellationToken);
        }
    }
}
