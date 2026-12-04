namespace SistemaEventos.Domain.Entidades
{
    public class Evento
    {
        public const int CapacidadMinima = 1;
        public const int CapacidadMaxima = 100;

        public int Id { get; set; }

        public string Nombre { get; set; } = null!;

        public string Descripcion { get; set; } = null!;

        public string Lugar { get; set; } = null!;

        public DateTime FechaEvento { get; set; }

        public int Capacidad { get; set; }

        public int PrecioEntrada { get; set; }

        public string BannerUrl { get; set; } = null!;

        public DateTime FechaCreacion { get; set; }




        public bool ValidarReglaNegocioFechaFutura()
        {
            return FechaEvento > DateTime.Now;
        }


        public bool ValidarReglaNegocioCapacidad()
        {
            return Capacidad >= CapacidadMinima && Capacidad <= CapacidadMaxima;
        }


        public bool ValidarReglaNegocioPrecio()
        {
            if (PrecioEntrada >= 0)
            {
                return true;
            }
            return false;
        }

        public bool ValidarReglasDeNegocio()
        {
            return ValidarReglaNegocioFechaFutura()
                && ValidarReglaNegocioCapacidad()
                && ValidarReglaNegocioPrecio();
        }
    }
}