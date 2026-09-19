using InmobiliariaAdo.Models;
using MySqlConnector;

namespace InmobiliariaAdo.Data
{
    public class InmuebleRepositorio
    {
        private readonly string _connString;

        // Obtiene la cadena de conexión configurada para acceder a la base de datos.
        public InmuebleRepositorio(
            IConfiguration config)
        {
            _connString =
                config.GetConnectionString("Default")
                ?? throw new InvalidOperationException(
                    "Falta ConnectionStrings:Default en appsettings.json.");
        }

        // Obtiene el listado completo de inmuebles con su propietario, tipo y estado.
        public async Task<List<Inmueble>> ListarAsync()
        {
            var lista = new List<Inmueble>();

            const string sql = @"
                SELECT
                    i.Id,
                    i.PropietarioId,
                    i.Direccion,
                    i.Uso,
                    i.TipoId,
                    i.Ambientes,
                    i.Superficie,
                    i.Coordenadas,
                    i.Precio,
                    i.Portada,
                    i.Suspendido,
                    CONCAT(p.Apellido, ', ', p.Nombre) AS PropietarioNombre,
                    t.Nombre AS TipoNombre,
                    CASE
                        WHEN i.Suspendido = 1 THEN 'Suspendido'
                        WHEN EXISTS (
                            SELECT 1
                            FROM Contratos c
                            WHERE c.InmuebleId = i.Id
                              AND c.FechaInicio <= CURDATE()
                              AND COALESCE(
                                    c.TerminacionAnticipada,
                                    c.FechaFin
                                  ) >= CURDATE()
                        ) THEN 'Alquilado'
                        ELSE 'Disponible'
                    END AS Estado
                FROM Inmuebles i
                JOIN Propietarios p
                    ON p.Id = i.PropietarioId
                JOIN TiposInmueble t
                    ON t.Id = i.TipoId
                ORDER BY i.Id DESC;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(new Inmueble
                {
                    Id = dr.GetInt32("Id"),
                    PropietarioId = dr.GetInt32("PropietarioId"),
                    Direccion = dr.GetString("Direccion"),
                    Uso = dr.GetString("Uso"),
                    TipoId = dr.GetInt32("TipoId"),
                    TipoNombre = dr.GetString("TipoNombre"),
                    Ambientes = dr.GetInt32("Ambientes"),
                    Superficie = dr.GetInt32("Superficie"),
                    Coordenadas =
                        dr.IsDBNull(
                            dr.GetOrdinal("Coordenadas"))
                            ? null
                            : dr.GetString("Coordenadas"),
                    Precio = dr.GetDecimal("Precio"),
                    Portada =
                        dr.IsDBNull(
                            dr.GetOrdinal("Portada"))
                            ? null
                            : dr.GetString("Portada"),
                    Suspendido = dr.GetBoolean("Suspendido"),
                    PropietarioNombre =
                        dr.GetString("PropietarioNombre"),
                    Estado =
                        dr.GetString("Estado")
                });
            }

            return lista;
        }

        // Guarda un nuevo inmueble y devuelve el Id generado.
        public async Task<int> CrearAsync(
            Inmueble x)
        {
            const string sql = @"
                INSERT INTO Inmuebles
                    (PropietarioId,
                     Direccion,
                     Uso,
                     TipoId,
                     Ambientes,
                     Superficie,
                     Coordenadas,
                     Precio,
                     Portada,
                     Suspendido)
                VALUES
                    (@prop,
                     @dir,
                     @uso,
                     @tipo,
                     @amb,
                     @sup,
                     @coord,
                     @pre,
                     @port,
                     @susp);";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@prop", x.PropietarioId);
            cmd.Parameters.AddWithValue("@dir", x.Direccion);
            cmd.Parameters.AddWithValue("@uso", x.Uso);
            cmd.Parameters.AddWithValue("@tipo", x.TipoId);
            cmd.Parameters.AddWithValue("@amb", x.Ambientes);
            cmd.Parameters.AddWithValue("@sup", x.Superficie);
            cmd.Parameters.AddWithValue("@coord", (object?)x.Coordenadas ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@pre", x.Precio);
            cmd.Parameters.AddWithValue("@port", (object?)x.Portada ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@susp", x.Suspendido);

            await cmd.ExecuteNonQueryAsync();

            return (int)cmd.LastInsertedId;
        }

        // Busca un inmueble por su Id y devuelve sus datos.
        public async Task<Inmueble?> ObtenerPorIdAsync(
            int id)
        {
            const string sql = @"
                SELECT i.Id,
                       i.PropietarioId,
                       i.Direccion,
                       i.Uso,
                       i.TipoId,
                       i.Ambientes,
                       i.Superficie,
                       i.Coordenadas,
                       i.Precio,
                       i.Portada,
                       i.Suspendido,
                       CONCAT(p.Apellido, ', ', p.Nombre) AS PropietarioNombre,
                       t.Nombre AS TipoNombre
                FROM Inmuebles i
                JOIN Propietarios p
                    ON p.Id = i.PropietarioId
                JOIN TiposInmueble t
                    ON t.Id = i.TipoId
                WHERE i.Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@id", id);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            if (await dr.ReadAsync())
            {
                return new Inmueble
                {
                    Id = dr.GetInt32("Id"),
                    PropietarioId = dr.GetInt32("PropietarioId"),
                    Direccion = dr.GetString("Direccion"),
                    Uso = dr.GetString("Uso"),
                    TipoId = dr.GetInt32("TipoId"),
                    TipoNombre = dr.GetString("TipoNombre"),
                    Ambientes = dr.GetInt32("Ambientes"),
                    Superficie = dr.GetInt32("Superficie"),
                    Coordenadas =
                        dr.IsDBNull(dr.GetOrdinal("Coordenadas"))
                            ? null
                            : dr.GetString("Coordenadas"),
                    Precio = dr.GetDecimal("Precio"),
                    Portada =
                        dr.IsDBNull(dr.GetOrdinal("Portada"))
                            ? null
                            : dr.GetString("Portada"),
                    Suspendido = dr.GetBoolean("Suspendido"),
                    PropietarioNombre =
                        dr.GetString("PropietarioNombre")
                };
            }

            return null;
        }

        // Actualiza los datos de un inmueble existente.
        public async Task<bool> ActualizarAsync(
            Inmueble inmueble)
        {
            const string sql = @"
                UPDATE Inmuebles
                SET PropietarioId = @prop,
                    Direccion = @dir,
                    Uso = @uso,
                    TipoId = @tipo,
                    Ambientes = @amb,
                    Superficie = @sup,
                    Coordenadas = @coord,
                    Precio = @pre,
                    Portada = @port,
                    Suspendido = @susp
                WHERE Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@prop", inmueble.PropietarioId);
            cmd.Parameters.AddWithValue("@dir", inmueble.Direccion);
            cmd.Parameters.AddWithValue("@uso", inmueble.Uso);
            cmd.Parameters.AddWithValue("@tipo", inmueble.TipoId);
            cmd.Parameters.AddWithValue("@amb", inmueble.Ambientes);
            cmd.Parameters.AddWithValue("@sup", inmueble.Superficie);
            cmd.Parameters.AddWithValue("@coord", (object?)inmueble.Coordenadas ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@pre", inmueble.Precio);
            cmd.Parameters.AddWithValue("@port", (object?)inmueble.Portada ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@susp", inmueble.Suspendido);
            cmd.Parameters.AddWithValue("@id", inmueble.Id);

            var rows =
                await cmd.ExecuteNonQueryAsync();

            return rows == 1;
        }

        // Obtiene los inmuebles disponibles en la fecha actual.
        public async Task<List<Inmueble>> ListarDisponiblesHoyAsync()
        {
            var lista = new List<Inmueble>();

            const string sql = @"
                SELECT inmueble.Id,
                       inmueble.PropietarioId,
                       inmueble.Direccion,
                       inmueble.Uso,
                       inmueble.TipoId,
                       inmueble.Ambientes,
                       inmueble.Superficie,
                       inmueble.Coordenadas,
                       inmueble.Precio,
                       inmueble.Portada,
                       inmueble.Suspendido,
                       CONCAT(propietario.Apellido, ', ', propietario.Nombre) AS PropietarioNombre,
                       t.Nombre AS TipoNombre
                FROM Inmuebles inmueble
                JOIN Propietarios propietario
                    ON inmueble.PropietarioId = propietario.Id
                JOIN TiposInmueble t
                    ON t.Id = inmueble.TipoId
                WHERE inmueble.Suspendido = 0
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM Contratos contratos
                      WHERE contratos.InmuebleId = inmueble.Id
                        AND CURDATE()
                            BETWEEN contratos.FechaInicio
                                AND contratos.FechaFin
                  )
                ORDER BY inmueble.Direccion;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(new Inmueble
                {
                    Id = dr.GetInt32("Id"),
                    PropietarioId = dr.GetInt32("PropietarioId"),
                    Direccion = dr.GetString("Direccion"),
                    Uso = dr.GetString("Uso"),
                    TipoId = dr.GetInt32("TipoId"),
                    TipoNombre = dr.GetString("TipoNombre"),
                    Ambientes = dr.GetInt32("Ambientes"),
                    Superficie = dr.GetInt32("Superficie"),
                    Coordenadas =
                        dr.IsDBNull(dr.GetOrdinal("Coordenadas"))
                            ? null
                            : dr.GetString("Coordenadas"),
                    Precio = dr.GetDecimal("Precio"),
                    Portada =
                        dr.IsDBNull(dr.GetOrdinal("Portada"))
                            ? null
                            : dr.GetString("Portada"),
                    Suspendido = dr.GetBoolean("Suspendido"),
                    PropietarioNombre =
                        dr.GetString("PropietarioNombre")
                });
            }

            return lista;
        }

        // Verifica si el inmueble tiene contratos asociados.
        public async Task<bool> TieneContratosAsync(
            int inmuebleId)
        {
            const string sql = @"
                SELECT EXISTS
                (
                    SELECT 1
                    FROM Contratos
                    WHERE InmuebleId = @id
                );";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                inmuebleId);

            var resultado =
                Convert.ToInt32(
                    await cmd.ExecuteScalarAsync());

            return resultado == 1;
        }

        // Elimina un inmueble por su Id.
        public async Task<bool> EliminarAsync(
            int id)
        {
            const string sql = @"
                DELETE FROM Inmuebles
                WHERE Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                id);

            var rows =
                await cmd.ExecuteNonQueryAsync();

            return rows == 1;
        }

        // Obtiene los inmuebles para utilizar en listas desplegables.
        public async Task<List<(int Id, string Texto)>> ListarParaComboAsync()
        {
            var res = new List<(int, string)>();

            const string sql = @"
                SELECT i.Id,
                       CONCAT(
                           i.Direccion,
                           ' — Prop: ',
                           p.Apellido,
                           ', ',
                           p.Nombre
                       ) AS texto
                FROM Inmuebles i
                JOIN Propietarios p
                    ON i.PropietarioId = p.Id
                ORDER BY i.Direccion;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                res.Add((
                    dr.GetInt32("Id"),
                    dr.GetString("texto")));
            }

            return res;
        }

        // Obtiene los inmuebles disponibles entre dos fechas.
        public async Task<List<Inmueble>> ListarLibresEntreFechasAsync(
            DateTime inicio,
            DateTime fin)
        {
            var lista = new List<Inmueble>();

            const string sql = @"
                SELECT i.Id,
                       i.Direccion,
                       i.Uso,
                       i.TipoId,
                       i.Ambientes,
                       i.Superficie,
                       i.Coordenadas,
                       i.Precio,
                       i.Portada,
                       i.Suspendido,
                       CONCAT(p.Apellido, ', ', p.Nombre) AS PropietarioNombre,
                       t.Nombre AS TipoNombre
                FROM Inmuebles i
                JOIN Propietarios p
                    ON i.PropietarioId = p.Id
                JOIN TiposInmueble t
                    ON i.TipoId = t.Id
                WHERE i.Suspendido = 0
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM Contratos c
                      WHERE c.InmuebleId = i.Id
                        AND (c.FechaInicio <= @fin
                         AND c.FechaFin >= @inicio)
                  )
                ORDER BY i.Direccion;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@inicio", inicio);
            cmd.Parameters.AddWithValue("@fin", fin);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(new Inmueble
                {
                    Id = dr.GetInt32("Id"),
                    Direccion = dr.GetString("Direccion"),
                    Uso = dr.GetString("Uso"),
                    TipoId = dr.GetInt32("TipoId"),
                    TipoNombre = dr.GetString("TipoNombre"),
                    Ambientes = dr.GetInt32("Ambientes"),
                    Superficie = dr.GetInt32("Superficie"),
                    Coordenadas =
                        dr.IsDBNull(dr.GetOrdinal("Coordenadas"))
                            ? null
                            : dr.GetString("Coordenadas"),
                    Precio = dr.GetDecimal("Precio"),
                    Portada =
                        dr.IsDBNull(dr.GetOrdinal("Portada"))
                            ? null
                            : dr.GetString("Portada"),
                    Suspendido = dr.GetBoolean("Suspendido"),
                    PropietarioNombre =
                        dr.GetString("PropietarioNombre")
                });
            }

            return lista;
        }
    }
}