namespace SistemaEventos.Application.DTOs
{
    public class EventoPublicoDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Lugar { get; set; } = string.Empty;
        public DateTime FechaEvento { get; set; }
        public string BannerUrl { get; set; } = string.Empty;
        public int Capacidad { get; set; }
        public int PrecioEntrada { get; set; }
        public int BoletosVendidos { get; set; }
        public int AsientosDisponibles => Math.Max(0, Capacidad - BoletosVendidos);
        public bool Agotado => AsientosDisponibles == 0;
    }
}
