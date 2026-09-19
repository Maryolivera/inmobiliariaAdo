namespace InmobiliariaAdo.Models
{
    public class Usuario
    {
        public int Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public string ClaveHash { get; set; } = string.Empty;

        public string Rol { get; set; } = "Empleado";

        public string Apellido { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public string? Avatar { get; set; }

        public bool Activo { get; set; } = true;

        // Devuelve el apellido y nombre del usuario en un solo texto.
        public string NombreCompleto => $"{Apellido} {Nombre}";
    }
}