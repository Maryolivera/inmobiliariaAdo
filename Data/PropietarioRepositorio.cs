using InmobiliariaAdo.Models;
using MySqlConnector;

namespace InmobiliariaAdo.Data
{
    public class PropietarioRepositorio
    {
        private readonly string _connString;

        // Obtiene la cadena de conexión configurada para acceder a la base de datos.
        public PropietarioRepositorio(
            IConfiguration config)
        {
            _connString =
                config.GetConnectionString("Default")
                ?? throw new InvalidOperationException(
                    "Falta ConnectionStrings:Default en appsettings.json.");
        }

        // Obtiene el listado de todos los propietarios ordenados por apellido y nombre.
        public async Task<List<Propietario>> ListarAsync()
        {
            var lista = new List<Propietario>();

            const string sql = @"
                SELECT Id,
                       DNI,
                       Nombre,
                       Apellido,
                       Domicilio,
                       Telefono,
                       Email
                FROM Propietarios
                ORDER BY Apellido, Nombre;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                var p = new Propietario
                {
                    Id = dr.GetInt32("Id"),
                    DNI = dr.GetString("DNI"),
                    Nombre = dr.GetString("Nombre"),
                    Apellido = dr.GetString("Apellido"),
                    Domicilio =
                        dr.IsDBNull(
                            dr.GetOrdinal("Domicilio"))
                            ? null
                            : dr.GetString("Domicilio"),
                    Telefono =
                        dr.IsDBNull(
                            dr.GetOrdinal("Telefono"))
                            ? null
                            : dr.GetString("Telefono"),
                    Email =
                        dr.IsDBNull(
                            dr.GetOrdinal("Email"))
                            ? null
                            : dr.GetString("Email")
                };

                lista.Add(p);
            }

            return lista;
        }

        // Guarda un nuevo propietario y devuelve el Id generado.
        public async Task<int> CrearAsync(
            Propietario p)
        {
            const string sql = @"
                INSERT INTO Propietarios
                    (DNI,
                     Nombre,
                     Apellido,
                     Domicilio,
                     Telefono,
                     Email)
                VALUES
                    (@dni,
                     @nom,
                     @ape,
                     @dom,
                     @tel,
                     @eml);";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);
            //agrega los parametros
            cmd.Parameters.AddWithValue(
                "@dni",
                p.DNI);

            cmd.Parameters.AddWithValue(
                "@nom",
                p.Nombre);

            cmd.Parameters.AddWithValue(
                "@ape",
                p.Apellido);

            cmd.Parameters.AddWithValue(
                "@dom",
                (object?)p.Domicilio ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@tel",
                (object?)p.Telefono ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@eml",
                (object?)p.Email ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();

            return (int)cmd.LastInsertedId;
        }

        // Busca un propietario por su Id y devuelve sus datos.
        public async Task<Propietario?> ObtenerPorIdAsync(
            int id)
        {
            const string sql = @"
                SELECT Id,
                       DNI,
                       Nombre,
                       Apellido,
                       Domicilio,
                       Telefono,
                       Email
                FROM Propietarios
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
                return new Propietario
                {
                    Id = dr.GetInt32("Id"),
                    DNI = dr.GetString("DNI"),
                    Nombre = dr.GetString("Nombre"),
                    Apellido = dr.GetString("Apellido"),
                    Domicilio =
                        dr.IsDBNull(
                            dr.GetOrdinal("Domicilio"))
                            ? null
                            : dr.GetString("Domicilio"),
                    Telefono =
                        dr.IsDBNull(
                            dr.GetOrdinal("Telefono"))
                            ? null
                            : dr.GetString("Telefono"),
                    Email =
                        dr.IsDBNull(
                            dr.GetOrdinal("Email"))
                            ? null
                            : dr.GetString("Email")
                };
            }

            return null;
        }

        // Actualiza los datos de un propietario existente.
        public async Task<bool> ActualizarAsync(
            Propietario p)
        {
            const string sql = @"
                UPDATE Propietarios
                SET DNI = @dni,
                    Nombre = @nom,
                    Apellido = @ape,
                    Domicilio = @dom,
                    Telefono = @tel,
                    Email = @eml
                WHERE Id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@dni",
                p.DNI);

            cmd.Parameters.AddWithValue(
                "@nom",
                p.Nombre);

            cmd.Parameters.AddWithValue(
                "@ape",
                p.Apellido);

            cmd.Parameters.AddWithValue(
                "@dom",
                (object?)p.Domicilio ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@tel",
                (object?)p.Telefono ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@eml",
                (object?)p.Email ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@id",
                p.Id);

            var rows =
                await cmd.ExecuteNonQueryAsync();

            return rows == 1;
        }

        // Elimina un propietario por su Id.
        public async Task<bool> EliminarAsync(
            int id)
        {
            const string sql = @"
                DELETE FROM Propietarios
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

        // Verifica si ya existe un propietario con el DNI indicado.
        public async Task<bool> ExisteDniAsync(
            string dni,
            int? excluirId = null)
        {
            var sql = @"
                SELECT COUNT(*)
                FROM Propietarios
                WHERE DNI = @dni";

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
                "@dni",
                dni);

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

        // Verifica si el propietario tiene inmuebles asociados.
        public async Task<bool> TieneInmueblesAsync(
            int propietarioId)
        {
            const string sql = @"
                SELECT EXISTS (
                    SELECT 1
                    FROM Inmuebles
                    WHERE PropietarioId = @id
                );";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                propietarioId);

            var resultado =
                Convert.ToInt32(
                    await cmd.ExecuteScalarAsync());

            return resultado == 1;
        }

        public async Task<List<Propietario>> ListarPaginadoAsync(
            int pagina,
            int cantidadPorPagina)
        {
            var lista = new List<Propietario>();

            var offset = (pagina - 1) * cantidadPorPagina;

            const string sql = @"
                SELECT Id, Dni, Apellido, Nombre, Telefono, Email
                FROM Propietarios
                ORDER BY Apellido, Nombre
                LIMIT @cantidad
                OFFSET @offset;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@cantidad", cantidadPorPagina);
            cmd.Parameters.AddWithValue("@offset", offset);

            await using var dr =
                await cmd.ExecuteReaderAsync();

            while (await dr.ReadAsync())
            {
                lista.Add(new Propietario
                {
                    Id = dr.GetInt32("Id"),
                    DNI = dr.GetString("Dni"),
                    Apellido = dr.GetString("Apellido"),
                    Nombre = dr.GetString("Nombre"),
                    Telefono = dr.GetString("Telefono"),
                    Email = dr.GetString("Email")
                });
            }

            return lista;
        }
//cuenta la cantidad total de propietarios 
public async Task<int> ContarAsync()
{
    const string sql = @"
        SELECT COUNT(*)
        FROM Propietarios;";

    await using var conn =
  
        new MySqlConnection(_connString);

    await conn.OpenAsync();

    await using var cmd =
        new MySqlCommand(sql, conn);

    return Convert.ToInt32(
        await cmd.ExecuteScalarAsync());
}

    }
}