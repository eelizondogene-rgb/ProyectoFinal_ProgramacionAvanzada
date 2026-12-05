using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SistemaEventos.Application.DTOs;
using SistemaEventos.Application.Interfaces;
using SistemaEventos.Application.Servicios;
using SistemaEventos.Domain.Entidades;
using SistemaEventos.Infrastructure.Datos;

namespace SistemaEventos.Infrastructure.Repositorios
{
    public class EventoRepository : IEventoRepository
    {
        private readonly ApplicationDbContext _context;

        public EventoRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Evento>> GetAllEventosAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.Eventos
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        public async Task<Evento?> GetEventoByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            return await _context.Eventos
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        }

        public async Task<bool> CreateEventoAsync(
            Evento evento,
            CancellationToken cancellationToken = default)
        {
            await _context.Eventos.AddAsync(evento, cancellationToken);
            return await _context.SaveChangesAsync(cancellationToken) > 0;
        }

        public async Task<ResultadoActualizacionEvento> UpdateEventoAsync(
            Evento evento,
            CancellationToken cancellationToken = default)
        {
            await using var transaccion = await _context.Database
                .BeginTransactionAsync(cancellationToken);

            try
            {
                var capacidadBloqueada = await BloquearCapacidadAsync(
                    evento.Id,
                    transaccion,
                    cancellationToken);

                if (capacidadBloqueada is null)
                {
                    await transaccion.RollbackAsync(cancellationToken);
                    return ResultadoActualizacionEvento.NoEncontrado();
                }

                var posicionesVendidas = await _context.Boletos
                    .Where(boleto => boleto.EventoId == evento.Id)
                    .Select(boleto => new
                    {
                        boleto.Asiento.Fila,
                        boleto.Asiento.Columna
                    })
                    .ToListAsync(cancellationToken);

                var capacidadMinima = CupoAsientos.CapacidadMinimaPorVentas(
                    posicionesVendidas.Select(posicion => (posicion.Fila, posicion.Columna)));

                if (evento.Capacidad < capacidadMinima)
                {
                    await transaccion.RollbackAsync(cancellationToken);
                    return ResultadoActualizacionEvento.CapacidadIncompatible(capacidadMinima);
                }

                var eventoExistente = await _context.Eventos
                    .FirstOrDefaultAsync(e => e.Id == evento.Id, cancellationToken);

                if (eventoExistente is null)
                {
                    await transaccion.RollbackAsync(cancellationToken);
                    return ResultadoActualizacionEvento.NoEncontrado();
                }

                eventoExistente.Nombre = evento.Nombre;
                eventoExistente.Descripcion = evento.Descripcion;
                eventoExistente.Lugar = evento.Lugar;
                eventoExistente.FechaEvento = evento.FechaEvento;
                eventoExistente.Capacidad = evento.Capacidad;
                eventoExistente.PrecioEntrada = evento.PrecioEntrada;
                eventoExistente.BannerUrl = evento.BannerUrl;

                await _context.SaveChangesAsync(cancellationToken);
                await transaccion.CommitAsync(cancellationToken);
                return ResultadoActualizacionEvento.Actualizado(eventoExistente);
            }
            catch (OperationCanceledException)
            {
                await transaccion.RollbackAsync(CancellationToken.None);
                throw;
            }
            catch
            {
                await transaccion.RollbackAsync(CancellationToken.None);
                return ResultadoActualizacionEvento.Fallido();
            }
        }

        public async Task<bool> DeleteEventoAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            var evento = await _context.Eventos
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

            if (evento == null)
            {
                return false;
            }

            if (await TieneComprasAsync(id, cancellationToken))
            {
                return false;
            }

            _context.Eventos.Remove(evento);
            return await _context.SaveChangesAsync(cancellationToken) > 0;
        }

        public Task<bool> TieneComprasAsync(int eventoId, CancellationToken cancellationToken = default)
        {
            return _context.Compras.AnyAsync(c => c.EventoId == eventoId, cancellationToken);
        }

        private async Task<int?> BloquearCapacidadAsync(
            int eventoId,
            IDbContextTransaction transaccion,
            CancellationToken cancellationToken)
        {
            var conexion = _context.Database.GetDbConnection();

            if (conexion.State != ConnectionState.Open)
            {
                await conexion.OpenAsync(cancellationToken);
            }

            await using var comando = conexion.CreateCommand();
            comando.Transaction = transaccion.GetDbTransaction();
            comando.CommandText = """
                SELECT Capacidad
                FROM Eventos WITH (UPDLOCK, ROWLOCK, HOLDLOCK)
                WHERE Id = @eventoId
                """;

            var parametro = comando.CreateParameter();
            parametro.ParameterName = "@eventoId";
            parametro.Value = eventoId;
            comando.Parameters.Add(parametro);

            var escalar = await comando.ExecuteScalarAsync(cancellationToken);

            if (escalar is null || escalar is DBNull)
            {
                return null;
            }

            return Convert.ToInt32(escalar);
        }
    }
}
