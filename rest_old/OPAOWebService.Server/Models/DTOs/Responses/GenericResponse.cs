namespace OPAOWebService.Server.Models.DTOs.Responses
{
    public class GenericResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
