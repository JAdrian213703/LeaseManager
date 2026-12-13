namespace LeaseManager.Api.Contracts.Clients;

public class ClientResponse
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NIP { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public int ContractsCount { get; set; }

    public decimal TotalContractsValue { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}