namespace SistemaEventos.Application.DTOs
{
    public class MiBoletoDto
    {
        public int BoletoId { get; set; }
        public int CompraId { get; set; }
        public int EventoId { get; set; }
        public string NombreEvento { get; set; } = string.Empty;
        public DateTime FechaEvento { get; set; }
        public string Lugar { get; set; } = string.Empty;
        public int Fila { get; set; }
        public int Columna { get; set; }
        public string Asiento => $"{(char)('A' + Fila - 1)}{Columna}";
    }
}
