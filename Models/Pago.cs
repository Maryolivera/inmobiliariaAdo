using System;
using System.ComponentModel.DataAnnotations;

namespace InmobiliariaAdo.Models
{
    public class Pago
    {
        public int Id { get; set; }

        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "El contrato es obligatorio")]
        public int ContratoId { get; set; }

        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "El número de pago debe ser mayor que cero")]
        [Display(Name = "Número de pago")]
        public int Numero { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Fecha de pago")]
        public DateTime FechaPago { get; set; }

        [Required(
            ErrorMessage = "El detalle es obligatorio")]
        [StringLength(
            255,
            ErrorMessage = "El detalle no puede superar los 255 caracteres")]
        public string Detalle { get; set; } = string.Empty;

        [Range(
            0.01,
            999999999,
            ErrorMessage = "El importe debe ser mayor que cero")]
        public decimal Importe { get; set; }

        public bool Anulado { get; set; }
    }
}