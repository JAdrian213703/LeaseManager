namespace LeaseManager.Api.Models;

public class Client
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NIP { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Kontrola współbieżności
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Relacja 1:N - umowy klienta
    public ICollection<LeaseContract> LeaseContracts { get; set; }
        = new List<LeaseContract>();
}