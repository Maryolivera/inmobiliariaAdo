using InmobiliariaAdo.Models;
using MySqlConnector;

namespace InmobiliariaAdo.Data
{
    public class TipoInmuebleRepositorio
    {
        private readonly string _connString;

        // Obtiene la cadena de conexión configurada para acceder a la base de datos.
        public TipoInmuebleRepositorio(
            IConfiguration config)
        {
            _connString =
                config.GetConnectionString("Default")
                ?? throw new InvalidOperationException(
                    "Falta ConnectionStrings:Default en appsettings.json.");
        }

        // Obtiene el listado completo de tipos de inmueble.
        public async Task<List<TipoInmueble>> ListarAsync()
        {
            var lista = new List<TipoInmueble>();

            const string sql = @"
                SELECT Id, Nombre
                FROM TiposInmueble
                ORDER BY Nombre;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(new TipoInmueble
                {
                    Id = dr.GetInt32("Id"),
                    Nombre = dr.GetString("Nombre")
                });
            }

            return lista;
        }

        // Busca un tipo de inmueble por su Id.
        public async Task<TipoInmueble?> ObtenerPorIdAsync(
            int id)
        {
            const string sql = @"
                SELECT Id, Nombre
                FROM TiposInmueble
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
                return new TipoInmueble
                {
                    Id = dr.GetInt32("Id"),
                    Nombre = dr.GetString("Nombre")
                };
            }

            return null;
        }

        // Guarda un nuevo tipo de inmueble y devuelve el Id generado.
        public async Task<int> CrearAsync(
            TipoInmueble tipo)
        {
            const string sql = @"
                INSERT INTO TiposInmueble
                    (Nombre)
                VALUES
                    (@nombre);";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@nombre",
                tipo.Nombre);

            await cmd.ExecuteNonQueryAsync();

            return (int)cmd.LastInsertedId;
        }

        // Actualiza los datos de un tipo de inmueble existente.
        public async Task<bool> ActualizarAsync(
            TipoInmueble tipo)
        {
            const string sql = @"
                UPDATE TiposInmueble
                SET Nombre = @nombre
                WHERE Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@nombre",
                tipo.Nombre);

            cmd.Parameters.AddWithValue(
                "@id",
                tipo.Id);

            var filas =
                await cmd.ExecuteNonQueryAsync();

            return filas == 1;
        }

        // Elimina un tipo de inmueble por su Id.
        public async Task<bool> EliminarAsync(
            int id)
        {
            const string sql = @"
                DELETE FROM TiposInmueble
                WHERE Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                id);

            var filas =
                await cmd.ExecuteNonQueryAsync();

            return filas == 1;
        }

        // Verifica si ya existe un tipo de inmueble con el nombre indicado.
        public async Task<bool> ExisteNombreAsync(
            string nombre,
            int? excluirId = null)
        {
            var sql = @"
                SELECT COUNT(*)
                FROM TiposInmueble
                WHERE Nombre = @nombre";

            if (excluirId.HasValue)
            {
                sql += " AND Id <> @id";
            }

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@nombre",
                nombre);

            if (excluirId.HasValue)
            {
                cmd.Parameters.AddWithValue(
                    "@id",
                    excluirId.Value);
            }

            var cantidad =
                Convert.ToInt32(
                    await cmd.ExecuteScalarAsync());

            return cantidad > 0;
        }

        // Verifica si el tipo de inmueble está asociado a algún inmueble.
        public async Task<bool> TieneInmueblesAsync(
            int tipoId)
        {
            const string sql = @"
                SELECT EXISTS
                (
                    SELECT 1
                    FROM Inmuebles
                    WHERE TipoId = @id
                );";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                tipoId);

            var resultado =
                Convert.ToInt32(
                    await cmd.ExecuteScalarAsync());

            return resultado == 1;
        }
    }
}