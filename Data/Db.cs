using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace InmobiliariaAdo.Data
{
    public class Db
    {
        private readonly string _connString;

        // Obtiene la cadena de conexión configurada para acceder a MySQL.
        public Db(IConfiguration config)
        {
            _connString = config.GetConnectionString("Default")
                ?? throw new InvalidOperationException(
                    "No se encontró la cadena de conexión Default.");
        }

        // Comprueba si la aplicación puede conectarse correctamente a la base de datos.
        public async Task<bool> ProbarConexionAsync()
        {
            try
            {
                using var conn =
                    new MySqlConnection(_connString);

                await conn.OpenAsync();

                using var cmd =
                    new MySqlCommand("SELECT 1", conn);

                var result =
                    await cmd.ExecuteScalarAsync();

                return result != null &&
                       Convert.ToInt32(result) == 1;
            }
            catch
            {
                // Si ocurre un error de conexión, devuelve false.
                return false;
            }
        }
    }
}
