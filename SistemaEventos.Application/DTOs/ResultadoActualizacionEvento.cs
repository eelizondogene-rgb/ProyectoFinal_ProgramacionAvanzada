using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Application.DTOs
{
    public enum EstadoActualizacionEvento
    {
        Actualizado = 0,
        NoEncontrado = 1,
        CapacidadIncompatibleConVentas = 2,
        Error = 3
    }

    public sealed class ResultadoActualizacionEvento
    {
        public EstadoActualizacionEvento Estado { get; init; }

        public int CapacidadMinimaRequerida { get; init; }

        public Evento? Evento { get; init; }

        public static ResultadoActualizacionEvento Actualizado(Evento evento)
        {
            return new ResultadoActualizacionEvento
            {
                Estado = EstadoActualizacionEvento.Actualizado,
                Evento = evento
            };
        }

        public static ResultadoActualizacionEvento NoEncontrado()
        {
            return new ResultadoActualizacionEvento
            {
                Estado = EstadoActualizacionEvento.NoEncontrado
            };
        }

        public static ResultadoActualizacionEvento CapacidadIncompatible(int capacidadMinimaRequerida)
        {
            return new ResultadoActualizacionEvento
            {
                Estado = EstadoActualizacionEvento.CapacidadIncompatibleConVentas,
                CapacidadMinimaRequerida = capacidadMinimaRequerida
            };
        }

        public static ResultadoActualizacionEvento Fallido()
        {
            return new ResultadoActualizacionEvento
            {
                Estado = EstadoActualizacionEvento.Error
            };
        }
    }
}
