using System.ComponentModel.DataAnnotations;

namespace SistemaEventos.Application.DTOs
{
    public class EventoDto
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Nombre { get; set; } = string.Empty;
        [Required, StringLength(150)]
        public string Descripcion { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Lugar { get; set; } = string.Empty;

        [Required]
        public DateTime? FechaEvento { get; set; }

        [Range(1, 100)]
        public int Capacidad { get; set; }

        [Range(0, int.MaxValue)]
        public int PrecioEntrada { get; set; }

        [Required, StringLength(500)]
        public string BannerUrl { get; set; } = string.Empty;
    }
}