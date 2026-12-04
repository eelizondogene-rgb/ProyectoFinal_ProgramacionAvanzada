using SistemaEventos.Application.Servicios;
using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Application.DTOs
{
    public sealed class ResultadoGuardadoCompra
    {
        public Compra? Compra { get; init; }

        public MotivoRechazoCompra Motivo { get; init; }

        public static ResultadoGuardadoCompra Exito(Compra compra)
        {
            return new ResultadoGuardadoCompra
            {
                Compra = compra,
                Motivo = MotivoRechazoCompra.Ninguno
            };
        }

        public static ResultadoGuardadoCompra Rechazo(MotivoRechazoCompra motivo)
        {
            return new ResultadoGuardadoCompra
            {
                Motivo = motivo
            };
        }
    }
}
