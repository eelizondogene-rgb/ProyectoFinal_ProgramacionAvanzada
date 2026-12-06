namespace SistemaEventos.IntegrationTests
{
    public sealed class RequiereSqlServerAttribute : FactAttribute
    {
        public const string Variable = "SISTEMAEVENTOS_TEST_CONNECTION";

        public RequiereSqlServerAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
            {
                Skip = $"Defina la variable de entorno {Variable} para ejecutar esta prueba. No se guarda en el repositorio.";
            }
        }
    }
}
