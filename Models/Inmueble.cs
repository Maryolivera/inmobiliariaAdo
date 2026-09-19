using System.ComponentModel.DataAnnotations;

namespace InmobiliariaAdo.Models
{
    public class Inmueble
    {
        public int Id { get; set; }

        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "El propietario es obligatorio")]
        [Display(Name = "Propietario")]
        public int PropietarioId { get; set; }

        [Required(
            ErrorMessage = "La dirección es obligatoria")]
        [StringLength(
            200,
            ErrorMessage = "La dirección no puede superar los 200 caracteres")]
        public string Direccion { get; set; } = string.Empty;

        [Required(
            ErrorMessage = "Debe especificar el uso")]
        [RegularExpression(
            "^(Residencial|Comercial)$",
            ErrorMessage = "El uso debe ser Residencial o Comercial")]
        [StringLength(20)]
        [Display(Name = "Uso")]
        public string Uso { get; set; } = "Residencial";

        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "Debe especificar el tipo de inmueble")]
        [Display(Name = "Tipo de Inmueble")]
        public int TipoId { get; set; }

        // Muestra el nombre del tipo de inmueble obtenido mediante un JOIN.
        public string? TipoNombre { get; set; }

        [Range(
            1,
            99,
            ErrorMessage = "Los ambientes deben ser entre 1 y 99")]
        public int Ambientes { get; set; }

        [Range(
            0,
            99999,
            ErrorMessage = "La superficie no puede ser negativa")]
        [Display(Name = "Superficie (m²)")]
        public int Superficie { get; set; }

        [Range(
            0.01,
            999999999,
            ErrorMessage = "El precio debe ser mayor que cero")]
        [Display(Name = "Precio")]
        public decimal Precio { get; set; }

        [StringLength(100)]
        public string? Coordenadas { get; set; }

        [StringLength(200)]
        [Display(Name = "Portada (imagen)")]
        public string? Portada { get; set; }

        [Display(Name = "Suspendido")]
        public bool Suspendido { get; set; } = false;

        // Muestra el nombre del propietario obtenido mediante un JOIN.
        [Display(Name = "Dueño")]
        public string? PropietarioNombre { get; set; }

        // Guarda el estado calculado del inmueble para mostrarlo en reportes.
        [Display(Name = "Estado")]
        public string Estado { get; set; } = string.Empty;
    }
}