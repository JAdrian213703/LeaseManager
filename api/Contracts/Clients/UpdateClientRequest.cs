using System.ComponentModel.DataAnnotations;

namespace LeaseManager.Api.Contracts.Clients;

public class UpdateClientRequest : CreateClientRequest
{
    [Required(ErrorMessage = "Wersja rekordu jest wymagana.")]
    [MinLength(8, ErrorMessage = "Niepoprawna wersja rekordu.")]
    [MaxLength(8, ErrorMessage = "Niepoprawna wersja rekordu.")]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}