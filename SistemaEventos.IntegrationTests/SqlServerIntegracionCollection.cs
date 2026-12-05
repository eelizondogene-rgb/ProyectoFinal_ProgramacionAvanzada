namespace SistemaEventos.IntegrationTests
{
    /// <summary>
    /// Agrupa las pruebas SQL Server para que no se ejecuten en paralelo entre clases.
    /// xUnit ejecuta clases distintas en paralelo por defecto; LimpiarYVerificarAsync
    /// compara conteos globales y falla si otra clase inserta datos a la vez.
    /// La concurrencia interna de cada prueba (compras/updates en paralelo) se conserva.
    /// </summary>
    public static class SqlServerIntegracion
    {
        public const string Nombre = "SqlServerIntegracion";
    }

    [CollectionDefinition(SqlServerIntegracion.Nombre, DisableParallelization = true)]
    public sealed class SqlServerIntegracionCollectionDefinition
    {
    }
}
