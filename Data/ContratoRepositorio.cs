using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using InmobiliariaAdo.Models;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace InmobiliariaAdo.Data
{
    public class ContratoRepositorio
    {
        private readonly string _connString;

        // Obtiene la cadena de conexión configurada para acceder a la base de datos.
        public ContratoRepositorio(
            IConfiguration config)
        {
            _connString =
                config.GetConnectionString("Default")
                ?? throw new InvalidOperationException(
                    "Falta ConnectionStrings:Default en appsettings.json.");
        }

        // Contiene la consulta base utilizada para obtener contratos con sus relaciones.
        private const string SELECT_JOIN = @"
            SELECT
              c.id,
              c.inmuebleId,
              c.inquilinoId,
              c.fechaInicio,
              c.fechaFin,
              c.montoMensual,
              c.terminacionAnticipada,
              i.direccion AS InmuebleNombre,
              CONCAT(p.apellido, ', ', p.nombre) AS PropietarioNombre,
              CONCAT(inq.apellido, ', ', inq.nombre) AS InquilinoNombre
            FROM contratos c
              JOIN inmuebles i
                ON i.id = c.inmuebleId
              JOIN propietarios p
                ON p.id = i.PropietarioId
              JOIN inquilinos inq
                ON inq.id = c.inquilinoId";

        // Obtiene un valor de texto y devuelve null si el campo está vacío.
        private static string? GetStringOrNull(
            MySqlDataReader dr,
            string name)
        {
            var i = dr.GetOrdinal(name);

            return dr.IsDBNull(i)
                ? null
                : dr.GetString(i);
        }

        // Convierte una fila de la base de datos en un objeto Contrato.
        private static Contrato Map(
            MySqlDataReader dr)
        {
            return new Contrato
            {
                Id = dr.GetInt32("id"),
                InmuebleId = dr.GetInt32("inmuebleId"),
                InquilinoId = dr.GetInt32("inquilinoId"),
                FechaInicio = dr.GetDateTime("fechaInicio"),
                FechaFin = dr.GetDateTime("fechaFin"),
                MontoMensual = dr.GetDecimal("montoMensual"),
                TerminacionAnticipada =
                    dr.IsDBNull(dr.GetOrdinal("terminacionAnticipada"))
                        ? null
                        : dr.GetDateTime("terminacionAnticipada"),
                InmuebleNombre =
                    GetStringOrNull(dr, "InmuebleNombre"),
                PropietarioNombre =
                    GetStringOrNull(dr, "PropietarioNombre"),
                InquilinoNombre =
                    GetStringOrNull(dr, "InquilinoNombre")
            };
        }

        // Obtiene el listado completo de contratos.
        public async Task<List<Contrato>> ListarAsync()
        {
            var lista = new List<Contrato>();

            var sql =
                SELECT_JOIN + " ORDER BY c.id DESC;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(Map(dr));
            }

            return lista;
        }

        // Obtiene los contratos asociados a un inmueble.
        public async Task<List<Contrato>> ListarPorInmuebleAsync(
            int inmuebleId)
        {
            var lista = new List<Contrato>();

            var sql = SELECT_JOIN + @"
                WHERE c.inmuebleId = @inmuebleId
                ORDER BY c.fechaInicio DESC;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@inmuebleId",
                inmuebleId);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(Map(dr));
            }

            return lista;
        }

        // Guarda un nuevo contrato y devuelve el Id generado.
        public async Task<int> CrearAsync(
            Contrato x)
        {
            const string sql = @"
                INSERT INTO contratos
                    (inmuebleId,
                     inquilinoId,
                     fechaInicio,
                     fechaFin,
                     montoMensual,
                     terminacionAnticipada)
                VALUES
                    (@inm,
                     @inq,
                     @ini,
                     @fin,
                     @monto,
                     @term);";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@inm", x.InmuebleId);
            cmd.Parameters.AddWithValue("@inq", x.InquilinoId);
            cmd.Parameters.AddWithValue("@ini", x.FechaInicio);
            cmd.Parameters.AddWithValue("@fin", x.FechaFin);
            cmd.Parameters.AddWithValue("@monto", x.MontoMensual);
            cmd.Parameters.AddWithValue(
                "@term",
                (object?)x.TerminacionAnticipada ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();

            return (int)cmd.LastInsertedId;
        }

        // Busca un contrato por su Id y devuelve sus datos.
        public async Task<Contrato?> ObtenerPorIdAsync(
            int id)
        {
            var sql =
                SELECT_JOIN + " WHERE c.id=@id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@id", id);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            return await dr.ReadAsync()
                ? Map(dr)
                : null;
        }

        // Actualiza los datos de un contrato existente.
        public async Task<bool> ActualizarAsync(
            Contrato x)
        {
            const string sql = @"
                UPDATE contratos
                SET inmuebleId = @inm,
                    inquilinoId = @inq,
                    fechaInicio = @ini,
                    fechaFin = @fin,
                    montoMensual = @monto,
                    terminacionAnticipada = @term
                WHERE id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@inm", x.InmuebleId);
            cmd.Parameters.AddWithValue("@inq", x.InquilinoId);
            cmd.Parameters.AddWithValue("@ini", x.FechaInicio);
            cmd.Parameters.AddWithValue("@fin", x.FechaFin);
            cmd.Parameters.AddWithValue("@monto", x.MontoMensual);
            cmd.Parameters.AddWithValue(
                "@term",
                (object?)x.TerminacionAnticipada ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", x.Id);

            return await cmd.ExecuteNonQueryAsync() == 1;
        }

        // Elimina un contrato por su Id.
        public async Task<bool> EliminarAsync(
            int id)
        {
            const string sql = @"
                DELETE FROM Contratos
                WHERE Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync() == 1;
        }

        // Verifica si existe un contrato que se superponga con el período indicado.
        public async Task<bool> ExisteSolapeAsync(
            int inmuebleId,
            DateTime inicio,
            DateTime fin,
            int? excluirId = null)
        {
            const string sql = @"
                SELECT 1
                FROM Contratos
                WHERE InmuebleId = @inmuebleId
                  AND (@excluirId IS NULL OR Id <> @excluirId)
                  AND FechaInicio < @fin
                  AND @inicio < COALESCE(
                        TerminacionAnticipada,
                        FechaFin)
                LIMIT 1;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@inmuebleId", inmuebleId);
            cmd.Parameters.AddWithValue("@inicio", inicio);
            cmd.Parameters.AddWithValue("@fin", fin);
            cmd.Parameters.AddWithValue(
                "@excluirId",
                (object?)excluirId ?? DBNull.Value);

            var resultado =
                await cmd.ExecuteScalarAsync();

            return resultado != null;
        }

        // Verifica si el contrato tiene pagos registrados.
        public async Task<bool> TienePagosAsync(
            int contratoId)
        {
            const string sql = @"
                SELECT EXISTS
                (
                    SELECT 1
                    FROM Pagos
                    WHERE ContratoId = @id
                );";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@id", contratoId);

            var resultado =
                Convert.ToInt32(
                    await cmd.ExecuteScalarAsync());

            return resultado == 1;
        }

        // Registra la fecha de terminación anticipada de un contrato.
        public async Task<bool> TerminarAnticipadoAsync(
            int contratoId,
            DateTime fecha)
        {
            const string sql = @"
                UPDATE Contratos
                SET TerminacionAnticipada = @fecha
                WHERE Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@fecha", fecha);
            cmd.Parameters.AddWithValue("@id", contratoId);

            return await cmd.ExecuteNonQueryAsync() == 1;
        }

        // Crea un nuevo contrato tomando como base uno existente.
        public async Task<int> RenovarAsync(
            int idOrigen,
            DateTime nuevoIni,
            DateTime nuevoFin,
            decimal nuevoMonto)
        {
            const string sqlGet =
                @"SELECT inmuebleId, inquilinoId
                  FROM contratos
                  WHERE id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            int? inmuebleId = null;
            int? inquilinoId = null;

            await using (var getCmd =
                new MySqlCommand(sqlGet, conn))
            {
                getCmd.Parameters.AddWithValue(
                    "@id",
                    idOrigen);

                await using var dr =
                    await getCmd.ExecuteReaderAsync();

                if (await dr.ReadAsync())
                {
                    inmuebleId =
                        dr.GetInt32("inmuebleId");

                    inquilinoId =
                        dr.GetInt32("inquilinoId");
                }
            }

            if (inmuebleId == null ||
                inquilinoId == null)
            {
                return 0;
            }

            const string sqlIns = @"
                INSERT INTO contratos
                    (inmuebleId,
                     inquilinoId,
                     fechaInicio,
                     fechaFin,
                     montoMensual)
                VALUES
                    (@inm,
                     @inq,
                     @ini,
                     @fin,
                     @monto);";

            await using var insCmd =
                new MySqlCommand(sqlIns, conn);

            insCmd.Parameters.AddWithValue("@inm", inmuebleId);
            insCmd.Parameters.AddWithValue("@inq", inquilinoId);
            insCmd.Parameters.AddWithValue("@ini", nuevoIni);
            insCmd.Parameters.AddWithValue("@fin", nuevoFin);
            insCmd.Parameters.AddWithValue("@monto", nuevoMonto);

            await insCmd.ExecuteNonQueryAsync();

            return (int)insCmd.LastInsertedId;
        }
         // Obtiene los contratos que se encuentran vigentes en una fecha determinada.
        public async Task<List<Contrato>> ListarVigentesAsync(
            DateTime hoy)
        {
            var lista = new List<Contrato>();

            var sql = SELECT_JOIN + @"
                WHERE @hoy
                    BETWEEN c.fechaInicio
                        AND c.fechaFin
                ORDER BY c.fechaFin;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@hoy",
                hoy);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(Map(dr));
            }

            return lista;
        }

        // Obtiene los contratos que finalizan dentro de la cantidad de días indicada.
        public async Task<List<Contrato>> ListarQueTerminanEnAsync(
            int dias)
        {
            var lista = new List<Contrato>();

            const string sql = @"
                SELECT c.id,
                       c.inmuebleId,
                       c.inquilinoId,
                       c.fechaInicio,
                       c.fechaFin,
                       c.montoMensual,
                       c.terminacionAnticipada,
                       i.direccion AS InmuebleNombre,
                       CONCAT(p.apellido, ', ', p.nombre) AS PropietarioNombre,
                       CONCAT(q.apellido, ', ', q.nombre) AS InquilinoNombre
                FROM contratos c
                JOIN inmuebles i
                    ON i.id = c.inmuebleId
                JOIN propietarios p
                    ON p.id = i.propietarioId
                JOIN inquilinos q
                    ON q.id = c.inquilinoId
                WHERE DATEDIFF(
                        COALESCE(
                            c.terminacionAnticipada,
                            c.fechaFin),
                        CURDATE())
                      BETWEEN 0 AND @dias
                ORDER BY COALESCE(
                    c.terminacionAnticipada,
                    c.fechaFin);";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@dias",
                dias);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(new Contrato
                {
                    Id = dr.GetInt32("id"),
                    InmuebleId = dr.GetInt32("inmuebleId"),
                    InquilinoId = dr.GetInt32("inquilinoId"),
                    FechaInicio = dr.GetDateTime("fechaInicio"),
                    FechaFin = dr.GetDateTime("fechaFin"),
                    MontoMensual = dr.GetDecimal("montoMensual"),
                    TerminacionAnticipada =
                        dr.IsDBNull(
                            dr.GetOrdinal("terminacionAnticipada"))
                            ? null
                            : dr.GetDateTime("terminacionAnticipada"),
                    InmuebleNombre =
                        dr.GetString("InmuebleNombre"),
                    PropietarioNombre =
                        dr.GetString("PropietarioNombre"),
                    InquilinoNombre =
                        dr.GetString("InquilinoNombre")
                });
            }

            return lista;
        }

        // Obtiene los contratos que finalizan dentro de un rango de días.
        public async Task<List<Contrato>> ListarQueTerminanEnRangoAsync(
            int minDias,
            int maxDias)
        {
            var lista = new List<Contrato>();

            const string sql = @"
                SELECT c.id,
                       c.inmuebleId,
                       c.inquilinoId,
                       c.fechaInicio,
                       c.fechaFin,
                       c.montoMensual,
                       c.terminacionAnticipada,
                       i.direccion AS InmuebleNombre,
                       CONCAT(p.apellido, ', ', p.nombre) AS PropietarioNombre,
                       CONCAT(q.apellido, ', ', q.nombre) AS InquilinoNombre
                FROM contratos c
                JOIN inmuebles i
                    ON i.id = c.inmuebleId
                JOIN propietarios p
                    ON p.id = i.propietarioId
                JOIN inquilinos q
                    ON q.id = c.inquilinoId
                WHERE DATEDIFF(
                        COALESCE(
                            c.terminacionAnticipada,
                            c.fechaFin),
                        CURDATE())
                      BETWEEN @min AND @max
                ORDER BY COALESCE(
                    c.terminacionAnticipada,
                    c.fechaFin);";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@min",
                minDias);

            cmd.Parameters.AddWithValue(
                "@max",
                maxDias);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(new Contrato
                {
                    Id = dr.GetInt32("id"),
                    InmuebleId = dr.GetInt32("inmuebleId"),
                    InquilinoId = dr.GetInt32("inquilinoId"),
                    FechaInicio = dr.GetDateTime("fechaInicio"),
                    FechaFin = dr.GetDateTime("fechaFin"),
                    MontoMensual = dr.GetDecimal("montoMensual"),
                    TerminacionAnticipada =
                        dr.IsDBNull(
                            dr.GetOrdinal("terminacionAnticipada"))
                            ? null
                            : dr.GetDateTime("terminacionAnticipada"),
                    InmuebleNombre =
                        dr.GetString("InmuebleNombre"),
                    PropietarioNombre =
                        dr.GetString("PropietarioNombre"),
                    InquilinoNombre =
                        dr.GetString("InquilinoNombre")
                });
            }

            return lista;
        }
    }
}       