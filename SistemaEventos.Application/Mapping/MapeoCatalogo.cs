using AutoMapper;
using SistemaEventos.Application.DTOs;
using SistemaEventos.Domain.Entidades;

namespace SistemaEventos.Application.Mapping
{
    public class MapeoCatalogo : Profile
    {
        public MapeoCatalogo()
        {
            CreateMap<Evento, EventoPublicoDto>()
                .ForMember(d => d.BoletosVendidos, o => o.Ignore());

            CreateMap<Boleto, MiBoletoDto>()
                .ForMember(d => d.BoletoId, o => o.MapFrom(b => b.Id))
                .ForMember(d => d.NombreEvento, o => o.MapFrom(b => b.Compra.Evento.Nombre))
                .ForMember(d => d.FechaEvento, o => o.MapFrom(b => b.Compra.Evento.FechaEvento))
                .ForMember(d => d.Lugar, o => o.MapFrom(b => b.Compra.Evento.Lugar))
                .ForMember(d => d.Fila, o => o.MapFrom(b => b.Asiento.Fila))
                .ForMember(d => d.Columna, o => o.MapFrom(b => b.Asiento.Columna));
        }
    }
}
