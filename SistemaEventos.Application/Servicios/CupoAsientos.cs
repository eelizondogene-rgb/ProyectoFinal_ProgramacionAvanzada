namespace SistemaEventos.Application.Servicios
{
    public enum MotivoRechazoCompra
    {
        Ninguno = 0,
        AsientoOcupado = 1,
        FueraDeCupo = 2,
        CapacidadInsuficiente = 3,
        DatosInvalidos = 4
    }

    public static class CupoAsientos
    {
        public const int Filas = 10;

        public const int Columnas = 10;

        public const int Maximo = Filas * Columnas;

        public const string MensajeAsientoOcupado =
            "Uno o más asientos ya no están disponibles.";

        public const string MensajeFueraDeCupo =
            "Uno o más asientos están fuera del cupo del evento.";

        public const string MensajeCapacidadInsuficiente =
            "No hay cupo suficiente para esta compra.";

        public static int Numero(int fila, int columna)
        {
            return (fila - 1) * Columnas + columna;
        }

        public static bool EstaEnCuadricula(int fila, int columna)
        {
            return fila >= 1
                && fila <= Filas
                && columna >= 1
                && columna <= Columnas;
        }

        public static bool PosicionPermitida(int fila, int columna, int capacidad)
        {
            if (!EstaEnCuadricula(fila, columna))
            {
                return false;
            }

            var numero = Numero(fila, columna);

            return numero >= 1 && numero <= capacidad && numero <= Maximo;
        }

        /// <summary>
        /// Capacidad mínima editable según la posición más alta vendida.
        /// Sin ventas el mínimo es 1.
        /// </summary>
        public static int CapacidadMinimaPorVentas(
            IEnumerable<(int Fila, int Columna)> asientosVendidos)
        {
            if (asientosVendidos is null)
            {
                return 1;
            }

            var maxima = 0;

            foreach (var (fila, columna) in asientosVendidos)
            {
                if (!EstaEnCuadricula(fila, columna))
                {
                    continue;
                }

                var numero = Numero(fila, columna);
                if (numero > maxima)
                {
                    maxima = numero;
                }
            }

            return maxima < 1 ? 1 : maxima;
        }

        public static MotivoRechazoCompra Evaluar(
            int capacidad,
            int boletosVendidos,
            IReadOnlyCollection<(int Fila, int Columna)> nuevas,
            IReadOnlySet<(int Fila, int Columna)> ocupadas)
        {
            foreach (var (fila, columna) in nuevas)
            {
                if (!EstaEnCuadricula(fila, columna))
                {
                    return MotivoRechazoCompra.DatosInvalidos;
                }

                if (!PosicionPermitida(fila, columna, capacidad))
                {
                    return MotivoRechazoCompra.FueraDeCupo;
                }
            }

            if (boletosVendidos < 0
                || (long)boletosVendidos + nuevas.Count > capacidad)
            {
                return MotivoRechazoCompra.CapacidadInsuficiente;
            }

            foreach (var posicion in nuevas)
            {
                if (ocupadas.Contains(posicion))
                {
                    return MotivoRechazoCompra.AsientoOcupado;
                }
            }

            return MotivoRechazoCompra.Ninguno;
        }
    }
}
