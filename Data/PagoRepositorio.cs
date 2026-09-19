using InmobiliariaAdo.Models;
using MySqlConnector;

namespace InmobiliariaAdo.Data
{
    public class PagoRepositorio
    {
        private readonly string _connString;

        // Obtiene la cadena de conexión configurada para acceder a la base de datos.
        public PagoRepositorio(
            IConfiguration config)
        {
            _connString =
                config.GetConnectionString("Default")
                ?? throw new InvalidOperationException(
                    "Falta ConnectionStrings:Default en appsettings.json.");
        }

        // Obtiene todos los pagos registrados para un contrato.
        public async Task<List<Pago>> ListarPorContratoAsync(
            int contratoId)
        {
            var lista = new List<Pago>();

            const string sql = @"
                SELECT Id,
                       ContratoId,
                       Numero,
                       FechaPago,
                       Detalle,
                       Importe,
                       Anulado
                FROM Pagos
                WHERE ContratoId = @c
                ORDER BY Numero;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@c",
                contratoId);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(new Pago
                {
                    Id = dr.GetInt32("Id"),
                    ContratoId = dr.GetInt32("ContratoId"),
                    Numero = dr.GetInt32("Numero"),
                    FechaPago = dr.GetDateTime("FechaPago"),
                    Detalle =
                        dr.IsDBNull(dr.GetOrdinal("Detalle"))
                            ? string.Empty
                            : dr.GetString("Detalle"),
                    Importe = dr.GetDecimal("Importe"),
                    Anulado = dr.GetBoolean("Anulado")
                });
            }

            return lista;
        }

        

        // Obtiene el próximo número de pago disponible para un contrato.
        public async Task<int> ObtenerSiguienteNumeroAsync(
            int contratoId)
        {
            const string sql = @"
                SELECT COALESCE(MAX(Numero), 0) + 1
                FROM Pagos
                WHERE ContratoId = @c;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@c",
                contratoId);

            var obj =
                await cmd.ExecuteScalarAsync();

            return Convert.ToInt32(obj);
        }

        // Guarda un nuevo pago y devuelve el Id generado.
        public async Task<int> CrearAsync(
            Pago x)
        {
            const string sql = @"
                INSERT INTO Pagos
                    (ContratoId,
                     Numero,
                     FechaPago,
                     Detalle,
                     Importe,
                     Anulado)
                VALUES
                    (@c,
                     @n,
                     @f,
                     @d,
                     @i,
                     0);";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@c",
                x.ContratoId);

            cmd.Parameters.AddWithValue(
                "@n",
                x.Numero);

            cmd.Parameters.AddWithValue(
                "@f",
                x.FechaPago);

            cmd.Parameters.AddWithValue(
                "@d",
                x.Detalle ?? string.Empty);

            cmd.Parameters.AddWithValue(
                "@i",
                x.Importe);

            await cmd.ExecuteNonQueryAsync();

            return (int)cmd.LastInsertedId;
        }

        // Busca un pago por su Id y devuelve sus datos.
        public async Task<Pago?> ObtenerPorIdAsync(
            int id)
        {
            const string sql = @"
                SELECT Id,
                       ContratoId,
                       Numero,
                       FechaPago,
                       Detalle,
                       Importe,
                       Anulado
                FROM Pagos
                WHERE Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                id);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            if (await dr.ReadAsync())
            {
                return new Pago
                {
                    Id = dr.GetInt32("Id"),
                    ContratoId = dr.GetInt32("ContratoId"),
                    Numero = dr.GetInt32("Numero"),
                    FechaPago = dr.GetDateTime("FechaPago"),
                    Detalle =
                        dr.IsDBNull(dr.GetOrdinal("Detalle"))
                            ? string.Empty
                            : dr.GetString("Detalle"),
                    Importe = dr.GetDecimal("Importe"),
                    Anulado = dr.GetBoolean("Anulado")
                };
            }

            return null;
        }

        // Anula un pago que todavía se encuentra activo.
        public async Task<bool> AnularAsync(
            int id)
        {
            const string sql = @"
                UPDATE Pagos
                SET Anulado = 1
                WHERE Id = @id
                  AND Anulado = 0;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                id);

            return await cmd.ExecuteNonQueryAsync() == 1;
        }

        // Obtiene el Id del contrato asociado a un pago.
        public async Task<int> ObtenerContratoIdAsync(
            int pagoId)
        {
            const string sql = @"
                SELECT ContratoId
                FROM Pagos
                WHERE Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                pagoId);

            var obj =
                await cmd.ExecuteScalarAsync();

            return obj == null
                ? 0
                : Convert.ToInt32(obj);
        }

        // Actualiza únicamente el detalle de un pago no anulado.
        public async Task<bool> EditarConceptoAsync(
            int id,
            string detalle)
        {
            const string sql = @"
                UPDATE Pagos
                SET Detalle = @d
                WHERE Id = @id
                  AND Anulado = 0;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@d",
                detalle ?? string.Empty);

            cmd.Parameters.AddWithValue(
                "@id",
                id);

            var rows =
                await cmd.ExecuteNonQueryAsync();

            return rows == 1;
        }

        // Obtiene el nombre del inquilino asociado a un contrato.
        public async Task<string> ObtenerInquilinoNombrePorContratoAsync(
            int contratoId)
        {
            const string sql = @"
                SELECT CONCAT(
                           i.Apellido,
                           ' ',
                           i.Nombre
                       ) AS InquilinoNombre
                FROM Contratos c
                JOIN Inquilinos i
                    ON c.InquilinoId = i.Id
                WHERE c.Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                contratoId);

            var obj =
                await cmd.ExecuteScalarAsync();

            return obj == null
                ? string.Empty
                : Convert.ToString(obj)!;
        }

        // Verifica si el contrato ya tiene registrada una multa por terminación anticipada.
        public async Task<bool> ExisteMultaAsync(
            int contratoId)
        {
            const string sql = @"
                SELECT EXISTS
                (
                    SELECT 1
                    FROM Pagos
                    WHERE ContratoId = @contratoId
                      AND Detalle = @detalle
                );";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@contratoId",
                contratoId);

            cmd.Parameters.AddWithValue(
                "@detalle",
                "Multa por terminación anticipada");

            var resultado =
                Convert.ToInt32(
                    await cmd.ExecuteScalarAsync());

            return resultado == 1;
        }

        // Cuenta los pagos de alquiler válidos de un contrato sin incluir multas.
        public async Task<int> ContarPagosAlquilerValidosAsync(
            int contratoId)
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM Pagos
                WHERE ContratoId = @contratoId
                  AND Anulado = 0
                  AND LOWER(
                        TRIM(
                            COALESCE(Detalle, '')
                        )
                      ) NOT LIKE
                      'multa por terminación anticipada%';";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@contratoId",
                contratoId);

            var resultado =
                await cmd.ExecuteScalarAsync();

            return Convert.ToInt32(resultado);
        }
    }
}