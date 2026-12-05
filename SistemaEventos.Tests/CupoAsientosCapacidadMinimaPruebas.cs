using SistemaEventos.Application.Servicios;

namespace SistemaEventos.Tests
{
    public class CupoAsientosCapacidadMinimaPruebas
    {
        [Fact]
        public void CapacidadMinimaPorVentas_SinVentas_EsUno()
        {
            var minimo = CupoAsientos.CapacidadMinimaPorVentas(Array.Empty<(int, int)>());

            Assert.Equal(1, minimo);
        }

        [Fact]
        public void CapacidadMinimaPorVentas_SoloA1_EsUno()
        {
            var minimo = CupoAsientos.CapacidadMinimaPorVentas(new[] { (1, 1) });

            Assert.Equal(1, minimo);
            Assert.Equal(1, CupoAsientos.Numero(1, 1));
        }

        [Fact]
        public void CapacidadMinimaPorVentas_SoloH10_EsOchenta()
        {
            var minimo = CupoAsientos.CapacidadMinimaPorVentas(new[] { (8, 10) });

            Assert.Equal(80, minimo);
            Assert.Equal(80, CupoAsientos.Numero(8, 10));
        }

        [Fact]
        public void CapacidadMinimaPorVentas_A1ConH10_EsOchenta()
        {
            var minimo = CupoAsientos.CapacidadMinimaPorVentas(new[] { (1, 1), (8, 10) });

            Assert.Equal(80, minimo);
        }

        [Fact]
        public void CapacidadMinimaPorVentas_SoloJ10_EsCien()
        {
            var minimo = CupoAsientos.CapacidadMinimaPorVentas(new[] { (10, 10) });

            Assert.Equal(100, minimo);
            Assert.Equal(100, CupoAsientos.Numero(10, 10));
        }
    }
}
