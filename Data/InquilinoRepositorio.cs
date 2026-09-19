using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using InmobiliariaAdo.Models;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace InmobiliariaAdo.Data
{
    public class InquilinoRepositorio
    {
        private readonly string _connString;

        // Obtiene la cadena de conexión configurada para acceder a la base de datos.
        public InquilinoRepositorio(
            IConfiguration config)
        {
            _connString =
                config.GetConnectionString("Default")
                ?? throw new InvalidOperationException(
                    "Falta ConnectionStrings:Default en appsettings.json.");
        }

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

        // Convierte una fila de la base de datos en un objeto Inquilino.
        private static Inquilino Map(
            MySqlDataReader dr)
        {
            return new Inquilino
            {
                Id = dr.GetInt32("id"),
                Nombre = dr.GetString("nombre"),
                Apellido = dr.GetString("apellido"),
                DNI = dr.GetString("dni"),
                Telefono = GetStringOrNull(
                    dr,
                    "telefono"),
                Email = GetStringOrNull(
                    dr,
                    "email")
            };
        }

        // Obtiene el listado de todos los inquilinos ordenados por apellido y nombre.
        public async Task<List<Inquilino>> ListarAsync()
        {
            var lista = new List<Inquilino>();

            const string sql = @"
                SELECT id,
                       nombre,
                       apellido,
                       dni,
                       telefono,
                       email
                FROM inquilinos
                ORDER BY apellido, nombre;";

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

        // Busca un inquilino por su Id y devuelve sus datos.
        public async Task<Inquilino?> ObtenerPorIdAsync(
            int id)
        {
            const string sql = @"
                SELECT id,
                       nombre,
                       apellido,
                       dni,
                       telefono,
                       email
                FROM inquilinos
                WHERE id = @id;";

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

            return await dr.ReadAsync()
                ? Map(dr)
                : null;
        }

        // Guarda un nuevo inquilino y devuelve el Id generado.
        public async Task<int> CrearAsync(
            Inquilino x)
        {
            const string sql = @"
                INSERT INTO inquilinos
                    (nombre,
                     apellido,
                     dni,
                     telefono,
                     email)
                VALUES
                    (@nom,
                     @ape,
                     @dni,
                     @tel,
                     @ema);";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@nom",
                x.Nombre);

            cmd.Parameters.AddWithValue(
                "@ape",
                x.Apellido);

            cmd.Parameters.AddWithValue(
                "@dni",
                x.DNI);

            cmd.Parameters.AddWithValue(
                "@tel",
                (object?)x.Telefono ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@ema",
                (object?)x.Email ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();

            return (int)cmd.LastInsertedId;
        }

        // Actualiza los datos de un inquilino existente.
        public async Task<bool> ActualizarAsync(
            Inquilino x)
        {
            const string sql = @"
                UPDATE inquilinos
                SET nombre = @nom,
                    apellido = @ape,
                    dni = @dni,
                    telefono = @tel,
                    email = @ema
                WHERE id = @id;";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                x.Id);

            cmd.Parameters.AddWithValue(
                "@nom",
                x.Nombre);

            cmd.Parameters.AddWithValue(
                "@ape",
                x.Apellido);

            cmd.Parameters.AddWithValue(
                "@dni",
                x.DNI);

            cmd.Parameters.AddWithValue(
                "@tel",
                (object?)x.Telefono ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@ema",
                (object?)x.Email ?? DBNull.Value);

            var rows =
                await cmd.ExecuteNonQueryAsync();

            return rows == 1;
        }

        // Elimina un inquilino por su Id.
        public async Task<bool> EliminarAsync(
            int id)
        {
            const string sql = @"
                DELETE FROM inquilinos
                WHERE id = @id;";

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

        // Verifica si ya existe un inquilino con el DNI indicado.
        public async Task<bool> ExisteDniAsync(
            string dni,
            int? excluirId = null)
        {
            var sql = @"
                SELECT COUNT(*)
                FROM inquilinos
                WHERE dni = @dni";

            if (excluirId.HasValue)
            {
                sql += " AND id <> @id";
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

        // Verifica si el inquilino tiene contratos asociados.
        public async Task<bool> TieneContratosAsync(
            int inquilinoId)
        {
            const string sql = @"
                SELECT EXISTS (
                    SELECT 1
                    FROM contratos
                    WHERE inquilinoId = @id
                );";

            await using var conn =
                new MySqlConnection(_connString);

            await conn.OpenAsync();

            await using var cmd =
                new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id",
                inquilinoId);

            var resultado =
                Convert.ToInt32(
                    await cmd.ExecuteScalarAsync());

            return resultado == 1;
        }
    }
}