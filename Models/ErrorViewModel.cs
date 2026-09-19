namespace InmobiliariaAdo.Models
{
    public class ErrorViewModel
    {
        // Guarda el identificador del error o de la solicitud.
        public string? RequestId { get; set; }

        // Indica si existe un identificador para mostrar en la vista.
        public bool ShowRequestId =>
            !string.IsNullOrEmpty(RequestId);
    }
}