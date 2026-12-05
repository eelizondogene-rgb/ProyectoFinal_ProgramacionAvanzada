using System.Data;
using System.Runtime.ExceptionServices;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SistemaEventos.Application.DTOs;
using SistemaEventos.Application.Servicios;
using SistemaEventos.Domain.Entidades;
using SistemaEventos.Infrastructure.Datos;
using SistemaEventos.Infrastructure.Repositorios;

namespace SistemaEventos.IntegrationTests
{
    [Collection(SqlServerIntegracion.Nombre)]
    public class CapacidadEventoPruebas
    {
        private static readonly TimeSpan EsperaMaximaDelBloqueo = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan EsperaMaximaOperacion = TimeSpan.FromSeconds(20);

        [RequiereSqlServer]
        public async Task Actualizar_Capacidad79ConH10Vendido_RechazaYNoPersiste()
        {
            await using var escenario = await EscenarioCapacidad.CrearAsync(capacidadInicial: 100);

            try
            {
                await escenario.InsertarBoletoHistoricoAsync(fila: 8, columna: 10);

                var resultado = await escenario.ActualizarCapacidadAsync(79);
                var capacidad = await escenario.ObtenerCapacidadAsync();

                Assert.Equal(EstadoActualizacionEvento.CapacidadIncompatibleConVentas, resultado.Estado);
                Assert.Equal(80, resultado.CapacidadMinimaRequerida);
                Assert.Equal(100, capacidad);
            }
            finally
            {
                await escenario.LimpiarYVerificarAsync();
            }
        }

        [RequiereSqlServer]
        public async Task Actualizar_Capacidad80ConH10Vendido_Permite()
        {
            await using var escenario = await EscenarioCapacidad.CrearAsync(capacidadInicial: 100);

            try
            {
                await escenario.InsertarBoletoHistoricoAsync(fila: 8, columna: 10);

                var resultado = await escenario.ActualizarCapacidadAsync(80);
                var capacidad = await escenario.ObtenerCapacidadAsync();

                Assert.Equal(EstadoActualizacionEvento.Actualizado, resultado.Estado);
                Assert.Equal(80, capacidad);
            }
            finally
            {
                await escenario.LimpiarYVerificarAsync();
            }
        }

        [RequiereSqlServer]
        public async Task Concurrencia_CompraI1YReduccionA80_QuedaConsistente()
        {
            await using var escenario = await EscenarioCapacidad.CrearAsync(capacidadInicial: 100);

            try
            {
                await escenario.InsertarBoletoHistoricoAsync(fila: 8, columna: 10);
                var (resultadoCompra, resultadoUpdate) = await escenario.CompraYUpdateEnParaleloAsync(
                    posicionCompra: (9, 1),
                    capacidadObjetivo: 80);

                var capacidad = await escenario.ObtenerCapacidadAsync();
                var tieneI1 = await escenario.ExisteBoletoAsync(9, 1);
                var maxPosicion = await escenario.ObtenerMaximaPosicionVendidaAsync();

                var compraOk = resultadoCompra.Compra is not null;
                var updateOk = resultadoUpdate.Estado == EstadoActualizacionEvento.Actualizado;

                Assert.True(compraOk || updateOk);
                Assert.True(capacidad >= maxPosicion);
                Assert.Equal(tieneI1, compraOk);

                if (compraOk && updateOk)
                {
                    Assert.True(capacidad >= 81);
                }

                if (!compraOk)
                {
                    Assert.True(
                        resultadoCompra.Motivo is MotivoRechazoCompra.FueraDeCupo
                            or MotivoRechazoCompra.CapacidadInsuficiente
                            or MotivoRechazoCompra.AsientoOcupado);
                    Assert.Equal(80, capacidad);
                }

                if (!updateOk)
                {
                    Assert.Equal(EstadoActualizacionEvento.CapacidadIncompatibleConVentas, resultadoUpdate.Estado);
                    Assert.True(capacidad >= 81);
                }
            }
            finally
            {
                await escenario.LimpiarYVerificarAsync();
            }
        }

        private sealed class EscenarioCapacidad : IAsyncDisposable
        {
            private readonly DbContextOptions<ApplicationDbContext> _opciones;
            private readonly int _eventoId;
            private readonly int _usuarioId;
            private readonly Conteos _conteosIniciales;
            private bool _limpiezaEjecutada;

            private EscenarioCapacidad(
                DbContextOptions<ApplicationDbContext> opciones,
                int eventoId,
                int usuarioId,
                Conteos conteosIniciales)
            {
                _opciones = opciones;
                _eventoId = eventoId;
                _usuarioId = usuarioId;
                _conteosIniciales = conteosIniciales;
            }

            public static async Task<EscenarioCapacidad> CrearAsync(int capacidadInicial)
            {
                var opciones = CrearOpciones();
                await using var contexto = new ApplicationDbContext(opciones);
                var conteosIniciales = await ContarGlobalesAsync(contexto);
                var usuarioId = await contexto.Usuarios
                    .OrderBy(usuario => usuario.Id)
                    .Select(usuario => (int?)usuario.Id)
                    .FirstOrDefaultAsync();

                if (usuarioId is null)
                {
                    throw new InvalidOperationException(
                        "La prueba necesita un usuario existente y no modifica ni crea usuarios.");
                }

                var sufijo = Guid.NewGuid().ToString("N")[..8];
                var evento = new Evento
                {
                    Nombre = $"CAP-{sufijo}",
                    Descripcion = "Prueba de capacidad aislada",
                    Lugar = "Prueba",
                    FechaEvento = new DateTime(2030, 1, 15),
                    Capacidad = capacidadInicial,
                    PrecioEntrada = 1000,
                    BannerUrl = "https://prueba.local/banner",
                    FechaCreacion = new DateTime(2026, 12, 4)
                };

                contexto.Eventos.Add(evento);
                await contexto.SaveChangesAsync();

                return new EscenarioCapacidad(opciones, evento.Id, usuarioId.Value, conteosIniciales);
            }

            public async Task InsertarBoletoHistoricoAsync(int fila, int columna)
            {
                await using var contexto = new ApplicationDbContext(_opciones);
                var asiento = new Asiento
                {
                    EventoId = _eventoId,
                    Fila = fila,
                    Columna = columna
                };
                var compra = new Compra
                {
                    UsuarioId = _usuarioId,
                    EventoId = _eventoId,
                    Fecha = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                    Total = 1000
                };

                contexto.Asientos.Add(asiento);
                contexto.Compras.Add(compra);
                await contexto.SaveChangesAsync();

                contexto.Boletos.Add(new Boleto
                {
                    AsientoId = asiento.Id,
                    CompraId = compra.Id,
                    EventoId = _eventoId
                });
                await contexto.SaveChangesAsync();
            }

            public async Task<ResultadoActualizacionEvento> ActualizarCapacidadAsync(int capacidad)
            {
                await using var contexto = new ApplicationDbContext(_opciones);
                var evento = await contexto.Eventos.AsNoTracking()
                    .FirstAsync(e => e.Id == _eventoId);

                evento.Capacidad = capacidad;
                return await new EventoRepository(contexto).UpdateEventoAsync(evento);
            }

            public async Task<(ResultadoGuardadoCompra Compra, ResultadoActualizacionEvento Update)> CompraYUpdateEnParaleloAsync(
                (int Fila, int Columna) posicionCompra,
                int capacidadObjetivo)
            {
                Evento eventoUpdate;
                await using (var contextoLectura = new ApplicationDbContext(_opciones))
                {
                    eventoUpdate = await contextoLectura.Eventos.AsNoTracking()
                        .FirstAsync(e => e.Id == _eventoId);
                }

                eventoUpdate.Capacidad = capacidadObjetivo;

                await using var puerta = new SqlConnection(Cadena());
                await puerta.OpenAsync();
                var identificadorPuerta = await EjecutarEscalarAsync(
                    puerta,
                    null,
                    "SELECT @@SPID",
                    EsperaMaximaDelBloqueo);
                await using var transaccionPuerta = (SqlTransaction)await puerta.BeginTransactionAsync();

                await EjecutarEscalarAsync(
                    puerta,
                    transaccionPuerta,
                    "SELECT Capacidad FROM Eventos WITH (UPDLOCK, HOLDLOCK) WHERE Id = @eventoId",
                    EsperaMaximaDelBloqueo,
                    ("@eventoId", _eventoId));

                await using var contextoCompra = new ApplicationDbContext(_opciones);
                await using var contextoUpdate = new ApplicationDbContext(_opciones);
                var sesionCompra = await AbrirYLeerSesionAsync(contextoCompra);
                var sesionUpdate = await AbrirYLeerSesionAsync(contextoUpdate);
                using var cancelacion = new CancellationTokenSource(EsperaMaximaOperacion);

                var tareaCompra = new CompraRepository(contextoCompra).GuardarCompraAsync(
                    CrearCompra(posicionCompra),
                    cancelacion.Token);
                var tareaUpdate = new EventoRepository(contextoUpdate).UpdateEventoAsync(
                    eventoUpdate,
                    cancelacion.Token);

                var puertaLiberada = false;
                Exception? excepcionPrincipal = null;

                try
                {
                    var esperas = await EsperarBloqueosAsync(
                        puerta,
                        transaccionPuerta,
                        identificadorPuerta,
                        sesionCompra,
                        sesionUpdate,
                        tareaCompra,
                        tareaUpdate);

                    Assert.Equal(2, esperas);

                    await transaccionPuerta.CommitAsync();
                    puertaLiberada = true;

                    return await EsperarAmbasOperacionesAsync(tareaCompra, tareaUpdate);
                }
                catch (Exception excepcion)
                {
                    excepcionPrincipal = excepcion;
                    throw;
                }
                finally
                {
                    var excepcionesDeCierre = new List<Exception>();

                    if (!puertaLiberada)
                    {
                        cancelacion.Cancel();
                        await RevertirPuertaAsync(transaccionPuerta, excepcionesDeCierre);
                    }

                    await EsperarCierreAsync(
                        tareaCompra,
                        ignorarCancelacion: !puertaLiberada,
                        excepcionPrincipal,
                        excepcionesDeCierre);
                    await EsperarCierreAsync(
                        tareaUpdate,
                        ignorarCancelacion: !puertaLiberada,
                        excepcionPrincipal,
                        excepcionesDeCierre);

                    if (excepcionesDeCierre.Count > 0)
                    {
                        if (excepcionPrincipal is not null)
                        {
                            var combinadas = new List<Exception> { excepcionPrincipal };
                            combinadas.AddRange(excepcionesDeCierre);
                            throw new AggregateException(combinadas);
                        }

                        if (excepcionesDeCierre.Count == 1)
                        {
                            ExceptionDispatchInfo.Capture(excepcionesDeCierre[0]).Throw();
                        }

                        throw new AggregateException(excepcionesDeCierre);
                    }
                }
            }

            public async Task<int> ObtenerCapacidadAsync()
            {
                await using var contexto = new ApplicationDbContext(_opciones);
                return await contexto.Eventos
                    .Where(e => e.Id == _eventoId)
                    .Select(e => e.Capacidad)
                    .SingleAsync();
            }

            public async Task<bool> ExisteBoletoAsync(int fila, int columna)
            {
                await using var contexto = new ApplicationDbContext(_opciones);
                return await contexto.Boletos.AnyAsync(b =>
                    b.EventoId == _eventoId
                    && b.Asiento.Fila == fila
                    && b.Asiento.Columna == columna);
            }

            public async Task<int> ObtenerMaximaPosicionVendidaAsync()
            {
                await using var contexto = new ApplicationDbContext(_opciones);
                var posiciones = await contexto.Boletos
                    .Where(b => b.EventoId == _eventoId)
                    .Select(b => new { b.Asiento.Fila, b.Asiento.Columna })
                    .ToListAsync();

                return CupoAsientos.CapacidadMinimaPorVentas(
                    posiciones.Select(p => (p.Fila, p.Columna)));
            }

            public async Task LimpiarYVerificarAsync()
            {
                if (_limpiezaEjecutada)
                {
                    return;
                }

                _limpiezaEjecutada = true;
                await using var contexto = new ApplicationDbContext(_opciones);
                await contexto.Boletos.Where(boleto => boleto.EventoId == _eventoId).ExecuteDeleteAsync();
                await contexto.Compras.Where(compra => compra.EventoId == _eventoId).ExecuteDeleteAsync();
                await contexto.Asientos.Where(asiento => asiento.EventoId == _eventoId).ExecuteDeleteAsync();
                await contexto.Eventos.Where(evento => evento.Id == _eventoId).ExecuteDeleteAsync();

                var conteosFinales = await ContarGlobalesAsync(contexto);
                Assert.Equal(_conteosIniciales, conteosFinales);
            }

            public async ValueTask DisposeAsync()
            {
                await LimpiarYVerificarAsync();
            }

            private Compra CrearCompra((int Fila, int Columna) posicion)
            {
                return new Compra
                {
                    UsuarioId = _usuarioId,
                    EventoId = _eventoId,
                    Fecha = DateTime.UtcNow,
                    Total = 1000,
                    Boletos =
                    [
                        new Boleto
                        {
                            Asiento = new Asiento
                            {
                                Fila = posicion.Fila,
                                Columna = posicion.Columna
                            }
                        }
                    ]
                };
            }

            private async Task<int> EsperarBloqueosAsync(
                SqlConnection puerta,
                SqlTransaction transaccionPuerta,
                int identificadorPuerta,
                int sesionCompra,
                int sesionUpdate,
                Task<ResultadoGuardadoCompra> tareaCompra,
                Task<ResultadoActualizacionEvento> tareaUpdate)
            {
                var limite = DateTime.UtcNow.Add(EsperaMaximaDelBloqueo);
                DiagnosticoConcurrencia? ultimoDiagnostico = null;

                while (DateTime.UtcNow < limite)
                {
                    DetectarExcepcionAnticipada(tareaCompra, tareaUpdate);

                    ultimoDiagnostico = await CapturarDiagnosticoAsync(
                        puerta,
                        transaccionPuerta,
                        sesionCompra,
                        sesionUpdate,
                        EsperaMaximaDelBloqueo,
                        identificadorPuerta);

                    var sesionesIniciadas = ultimoDiagnostico.Sesiones
                        .Where(sesion => sesion.Iniciada)
                        .Select(sesion => sesion.SessionId)
                        .Distinct()
                        .Count();

                    var sesionesEnContencion = ultimoDiagnostico.Sesiones
                        .Where(sesion => sesion.ContencionConPuerta)
                        .Where(sesion => sesion.TieneEvidenciaSobreEvento)
                        .Select(sesion => sesion.SessionId)
                        .Distinct()
                        .Count();

                    if (sesionesIniciadas == 2 && sesionesEnContencion == 2)
                    {
                        return sesionesEnContencion;
                    }

                    await Task.Delay(TimeSpan.FromMilliseconds(200));
                }

                throw new TimeoutException(
                    "La compra y la actualización no quedaron en espera de bloqueo dentro del tiempo máximo."
                    + Environment.NewLine
                    + (ultimoDiagnostico?.Describir() ?? "Sin diagnóstico de sesiones."));
            }

            private static void DetectarExcepcionAnticipada(
                Task<ResultadoGuardadoCompra> tareaCompra,
                Task<ResultadoActualizacionEvento> tareaUpdate)
            {
                if (tareaCompra.IsFaulted && tareaUpdate.IsFaulted)
                {
                    var errores = new List<Exception>();
                    errores.AddRange(tareaCompra.Exception?.Flatten().InnerExceptions ?? []);
                    errores.AddRange(tareaUpdate.Exception?.Flatten().InnerExceptions ?? []);
                    throw new AggregateException(
                        "La compra y la actualización fallaron antes de detectar la contención esperada.",
                        errores);
                }

                if (tareaCompra.IsFaulted)
                {
                    ExceptionDispatchInfo.Capture(
                        tareaCompra.Exception?.Flatten().InnerExceptions.FirstOrDefault()
                        ?? tareaCompra.Exception!).Throw();
                }

                if (tareaUpdate.IsFaulted)
                {
                    ExceptionDispatchInfo.Capture(
                        tareaUpdate.Exception?.Flatten().InnerExceptions.FirstOrDefault()
                        ?? tareaUpdate.Exception!).Throw();
                }
            }

            private static async Task<DiagnosticoConcurrencia> CapturarDiagnosticoAsync(
                SqlConnection conexion,
                SqlTransaction transaccion,
                int sesionUno,
                int sesionDos,
                TimeSpan esperaMaxima,
                int sesionPuerta)
            {
                var sesiones = new Dictionary<int, EstadoSesion>
                {
                    [sesionUno] = new EstadoSesion(sesionUno),
                    [sesionDos] = new EstadoSesion(sesionDos)
                };
                var esperas = new List<EsperaSesion>();

                await using (var comando = conexion.CreateCommand())
                {
                    comando.Transaction = transaccion;
                    comando.CommandTimeout = (int)Math.Ceiling(esperaMaxima.TotalSeconds);
                    comando.CommandText = """
                        SELECT request.session_id,
                               request.[status],
                               request.wait_type,
                               request.blocking_session_id
                        FROM sys.dm_exec_requests AS request
                        WHERE request.session_id IN (@sesionUno, @sesionDos)
                        """;
                    comando.Parameters.Add(new SqlParameter("@sesionUno", SqlDbType.Int) { Value = sesionUno });
                    comando.Parameters.Add(new SqlParameter("@sesionDos", SqlDbType.Int) { Value = sesionDos });

                    await using var lector = await comando.ExecuteReaderAsync();

                    while (await lector.ReadAsync())
                    {
                        var id = LeerEnteroRequerido(lector, 0, "sys.dm_exec_requests.session_id");
                        var estado = sesiones[id];
                        estado.RequestStatus = lector.IsDBNull(1) ? null : lector.GetString(1);
                        estado.WaitType = lector.IsDBNull(2) ? null : lector.GetString(2);
                        estado.BlockingSessionId = LeerEnteroNullable(
                            lector,
                            3,
                            "sys.dm_exec_requests.blocking_session_id");
                        estado.Iniciada = true;
                        sesiones[id] = estado;
                    }
                }

                await using (var comando = conexion.CreateCommand())
                {
                    comando.Transaction = transaccion;
                    comando.CommandTimeout = (int)Math.Ceiling(esperaMaxima.TotalSeconds);
                    comando.CommandText = """
                        SELECT espera.session_id,
                               espera.wait_type,
                               espera.blocking_session_id,
                               espera.resource_description
                        FROM sys.dm_os_waiting_tasks AS espera
                        WHERE espera.session_id IN (@sesionUno, @sesionDos)
                          AND espera.wait_type LIKE N'LCK%'
                        """;
                    comando.Parameters.Add(new SqlParameter("@sesionUno", SqlDbType.Int) { Value = sesionUno });
                    comando.Parameters.Add(new SqlParameter("@sesionDos", SqlDbType.Int) { Value = sesionDos });

                    await using var lector = await comando.ExecuteReaderAsync();

                    while (await lector.ReadAsync())
                    {
                        var bloqueo = new EsperaSesion(
                            LeerEnteroRequerido(lector, 0, "sys.dm_os_waiting_tasks.session_id"),
                            lector.IsDBNull(1) ? string.Empty : lector.GetString(1),
                            LeerEnteroNullable(
                                lector,
                                2,
                                "sys.dm_os_waiting_tasks.blocking_session_id"),
                            lector.IsDBNull(3) ? string.Empty : lector.GetString(3));
                        esperas.Add(bloqueo);

                        if (sesiones.TryGetValue(bloqueo.SessionId, out var estado))
                        {
                            estado.Iniciada = true;
                            estado.WaitType = string.IsNullOrWhiteSpace(estado.WaitType)
                                ? bloqueo.WaitType
                                : estado.WaitType;
                            estado.BlockingSessionId ??= bloqueo.BlockingSessionId;
                            sesiones[bloqueo.SessionId] = estado;
                        }
                    }
                }

                await using (var comando = conexion.CreateCommand())
                {
                    comando.Transaction = transaccion;
                    comando.CommandTimeout = (int)Math.Ceiling(esperaMaxima.TotalSeconds);
                    comando.CommandText = """
                        SELECT lock.request_session_id,
                               lock.request_status,
                               lock.request_mode,
                               lock.resource_type,
                               COALESCE(OBJECT_NAME(partition_data.object_id), OBJECT_NAME(lock.resource_associated_entity_id), N'?') AS objeto
                        FROM sys.dm_tran_locks AS lock
                        LEFT JOIN sys.partitions AS partition_data
                            ON partition_data.hobt_id = lock.resource_associated_entity_id
                        WHERE lock.request_session_id IN (@sesionUno, @sesionDos)
                          AND lock.resource_database_id = DB_ID()
                        """;
                    comando.Parameters.Add(new SqlParameter("@sesionUno", SqlDbType.Int) { Value = sesionUno });
                    comando.Parameters.Add(new SqlParameter("@sesionDos", SqlDbType.Int) { Value = sesionDos });

                    await using var lector = await comando.ExecuteReaderAsync();

                    while (await lector.ReadAsync())
                    {
                        var id = LeerEnteroRequerido(lector, 0, "sys.dm_tran_locks.request_session_id");
                        var requestStatus = lector.IsDBNull(1) ? string.Empty : lector.GetString(1);
                        var requestMode = lector.IsDBNull(2) ? string.Empty : lector.GetString(2);
                        var resourceType = lector.IsDBNull(3) ? string.Empty : lector.GetString(3);
                        var objeto = lector.IsDBNull(4) ? string.Empty : lector.GetString(4);

                        if (!sesiones.TryGetValue(id, out var estado))
                        {
                            continue;
                        }

                        estado.Iniciada = true;
                        estado.RecursosBloqueados.Add(
                            $"{requestStatus}:{requestMode}:{resourceType}:{objeto}");
                        estado.LockCount++;

                        if (string.Equals(objeto, "Eventos", StringComparison.OrdinalIgnoreCase))
                        {
                            estado.TieneLockEnEvento = true;

                            if (string.Equals(requestStatus, "WAIT", StringComparison.OrdinalIgnoreCase))
                            {
                                estado.EsperaSobreEvento = true;
                            }
                        }

                        sesiones[id] = estado;
                    }
                }

                var idsSesiones = sesiones.Keys.ToArray();

                foreach (var id in idsSesiones)
                {
                    var actual = sesiones[id];
                    var bloqueaDirectamente = esperas.Any(espera =>
                        espera.SessionId == id
                        && espera.BlockingSessionId == sesionPuerta);

                    var bloqueaIndirectamente = esperas.Any(espera =>
                        espera.SessionId == id
                        && espera.BlockingSessionId is int bloqueador
                        && bloqueador != sesionPuerta
                        && esperas.Any(otra =>
                            otra.SessionId == bloqueador
                            && otra.BlockingSessionId == sesionPuerta));

                    actual.ContencionConPuerta = bloqueaDirectamente || bloqueaIndirectamente;
                    actual.TieneEvidenciaSobreEvento = actual.TieneLockEnEvento
                        || actual.EsperaSobreEvento
                        || esperas.Any(espera =>
                            espera.SessionId == id
                            && !string.IsNullOrWhiteSpace(espera.ResourceDescription));
                    sesiones[id] = actual;
                }

                return new DiagnosticoConcurrencia(
                    sesiones.Values.OrderBy(sesion => sesion.SessionId).ToList(),
                    esperas);
            }

            private static async Task<int> AbrirYLeerSesionAsync(ApplicationDbContext contexto)
            {
                await contexto.Database.OpenConnectionAsync();
                var conexion = contexto.Database.GetDbConnection();
                await using var comando = conexion.CreateCommand();
                comando.CommandTimeout = (int)EsperaMaximaDelBloqueo.TotalSeconds;
                comando.CommandText = "SELECT @@SPID";
                var sesion = await comando.ExecuteScalarAsync();

                if (sesion is null || sesion is DBNull)
                {
                    throw new InvalidOperationException(
                        "No se pudo obtener @@SPID para la sesión del contexto de prueba.");
                }

                return ConvertirEntero(sesion, "@@SPID");
            }

            private static async Task<(ResultadoGuardadoCompra Compra, ResultadoActualizacionEvento Update)> EsperarAmbasOperacionesAsync(
                Task<ResultadoGuardadoCompra> tareaCompra,
                Task<ResultadoActualizacionEvento> tareaUpdate)
            {
                var ambas = Task.WhenAll(tareaCompra, tareaUpdate);

                try
                {
                    await ambas;
                    return (await tareaCompra, await tareaUpdate);
                }
                catch
                {
                    if (ambas.Exception is { InnerExceptions.Count: > 1 })
                    {
                        throw ambas.Exception;
                    }

                    throw;
                }
            }

            private static async Task EsperarCierreAsync(
                Task tarea,
                bool ignorarCancelacion,
                Exception? excepcionPrincipal,
                ICollection<Exception> excepciones)
            {
                if (tarea.IsCompletedSuccessfully)
                {
                    return;
                }

                try
                {
                    await tarea;
                }
                catch (OperationCanceledException) when (ignorarCancelacion)
                {
                }
                catch (Exception excepcion)
                {
                    if (!YaRegistrada(excepcion, excepcionPrincipal, excepciones))
                    {
                        excepciones.Add(excepcion);
                    }
                }
            }

            private static bool YaRegistrada(
                Exception candidata,
                Exception? excepcionPrincipal,
                ICollection<Exception> excepciones)
            {
                if (ReferenceEquals(candidata, excepcionPrincipal) || excepciones.Contains(candidata))
                {
                    return true;
                }

                return excepcionPrincipal is AggregateException agregada
                    && agregada.Flatten().InnerExceptions.Any(interna => ReferenceEquals(interna, candidata));
            }

            private static async Task RevertirPuertaAsync(
                SqlTransaction transaccionPuerta,
                ICollection<Exception> excepciones)
            {
                try
                {
                    await transaccionPuerta.RollbackAsync();
                }
                catch (InvalidOperationException)
                {
                }
                catch (Exception excepcion)
                {
                    excepciones.Add(excepcion);
                }
            }

            private static async Task<int> EjecutarEscalarAsync(
                SqlConnection conexion,
                SqlTransaction? transaccion,
                string consulta,
                TimeSpan esperaMaxima,
                params (string Nombre, int Valor)[] parametros)
            {
                await using var comando = conexion.CreateCommand();
                comando.Transaction = transaccion;
                comando.CommandTimeout = (int)Math.Ceiling(esperaMaxima.TotalSeconds);
                comando.CommandText = consulta;

                foreach (var (nombre, valor) in parametros)
                {
                    comando.Parameters.Add(new SqlParameter(nombre, SqlDbType.Int) { Value = valor });
                }

                var resultado = await comando.ExecuteScalarAsync();

                if (resultado is null || resultado is DBNull)
                {
                    throw new InvalidOperationException(
                        "SQL Server no devolvió el diagnóstico de bloqueo. Compruebe el permiso VIEW SERVER STATE.");
                }

                return ConvertirEntero(resultado, "diagnóstico escalar");
            }

            private static int LeerEnteroRequerido(
                SqlDataReader lector,
                int indice,
                string columna)
            {
                if (lector.IsDBNull(indice))
                {
                    throw new InvalidOperationException(
                        $"La columna {columna} devolvió NULL y se esperaba un valor numérico.");
                }

                return ConvertirEntero(lector.GetValue(indice), columna);
            }

            private static int? LeerEnteroNullable(
                SqlDataReader lector,
                int indice,
                string columna)
            {
                if (lector.IsDBNull(indice))
                {
                    return null;
                }

                return ConvertirEntero(lector.GetValue(indice), columna);
            }

            private static int ConvertirEntero(object valor, string columna)
            {
                try
                {
                    return valor switch
                    {
                        byte numero => numero,
                        short numero => numero,
                        int numero => numero,
                        long numero when numero is >= int.MinValue and <= int.MaxValue => (int)numero,
                        _ => Convert.ToInt32(valor)
                    };
                }
                catch (Exception ex) when (ex is InvalidCastException or OverflowException or FormatException)
                {
                    throw new InvalidCastException(
                        $"No se pudo convertir la columna {columna} al tipo Int32. "
                        + $"Tipo recibido: {valor.GetType().FullName}, valor: {valor}.",
                        ex);
                }
            }

            private static DbContextOptions<ApplicationDbContext> CrearOpciones()
            {
                return new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlServer(Cadena(), sql => sql.CommandTimeout((int)EsperaMaximaOperacion.TotalSeconds))
                    .Options;
            }

            private static string Cadena()
            {
                var cadena = Environment.GetEnvironmentVariable(RequiereSqlServerAttribute.Variable);
                if (string.IsNullOrWhiteSpace(cadena))
                {
                    throw new InvalidOperationException(
                        $"La variable de entorno {RequiereSqlServerAttribute.Variable} no está definida.");
                }

                return cadena;
            }

            private static async Task<Conteos> ContarGlobalesAsync(ApplicationDbContext contexto)
            {
                return new Conteos(
                    await contexto.Usuarios.CountAsync(),
                    await contexto.Eventos.CountAsync(),
                    await contexto.Compras.CountAsync(),
                    await contexto.Asientos.CountAsync(),
                    await contexto.Boletos.CountAsync());
            }
        }

        private readonly record struct Conteos(
            int Usuarios,
            int Eventos,
            int Compras,
            int Asientos,
            int Boletos);

        private sealed class DiagnosticoConcurrencia(
            IReadOnlyList<EstadoSesion> sesiones,
            IReadOnlyList<EsperaSesion> esperas)
        {
            public IReadOnlyList<EstadoSesion> Sesiones { get; } = sesiones;

            public string Describir()
            {
                var detalles = Sesiones.Select(sesion =>
                    $"SPID {sesion.SessionId} | Iniciada={sesion.Iniciada} | Estado={sesion.RequestStatus ?? "(sin request)"}"
                    + $" | Wait={sesion.WaitType ?? "(sin wait)"} | Bloqueador={sesion.BlockingSessionId?.ToString() ?? "(none)"}"
                    + $" | LockCount={sesion.LockCount} | LockEventos={sesion.TieneLockEnEvento}"
                    + $" | EsperaEventos={sesion.EsperaSobreEvento} | ContencionConPuerta={sesion.ContencionConPuerta}"
                    + $" | Recursos=[{string.Join(", ", sesion.RecursosBloqueados)}]");

                var detalleEsperas = esperas.Count == 0
                    ? "Esperas LCK: ninguna."
                    : "Esperas LCK: "
                      + string.Join(
                          " | ",
                          esperas.Select(espera =>
                              $"SPID {espera.SessionId} wait={espera.WaitType} blocker={espera.BlockingSessionId?.ToString() ?? "(none)"} resource={espera.ResourceDescription}"));

                return string.Join(Environment.NewLine, detalles) + Environment.NewLine + detalleEsperas;
            }
        }

        private sealed class EstadoSesion(int sessionId)
        {
            public int SessionId { get; } = sessionId;

            public bool Iniciada { get; set; }

            public string? RequestStatus { get; set; }

            public string? WaitType { get; set; }

            public int? BlockingSessionId { get; set; }

            public int LockCount { get; set; }

            public bool TieneLockEnEvento { get; set; }

            public bool EsperaSobreEvento { get; set; }

            public bool ContencionConPuerta { get; set; }

            public bool TieneEvidenciaSobreEvento { get; set; }

            public List<string> RecursosBloqueados { get; } = [];
        }

        private sealed class EsperaSesion(
            int sessionId,
            string waitType,
            int? blockingSessionId,
            string resourceDescription)
        {
            public int SessionId { get; } = sessionId;

            public string WaitType { get; } = waitType;

            public int? BlockingSessionId { get; } = blockingSessionId;

            public string ResourceDescription { get; } = resourceDescription;
        }
    }
}
