namespace LeaseManager.Api.Models;

public class LeaseContract
{
    public int Id { get; set; }

    // Numer umowy leasingowej
    public string Name { get; set; } = string.Empty;

    // Leasingobiorca
    public int ClientId { get; set; }

    public Client Client { get; set; } = null!;

    // Przedmiot leasingu
    public string AssetName { get; set; } = string.Empty;

    // Parametry finansowania
    public decimal NetValue { get; set; }

    public decimal InitialPaymentPercent { get; set; }

    public decimal ResidualValuePercent { get; set; }

    // Okres obowiązywania umowy
    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    // Status umowy
    public ContractStatus Status { get; set; }
        = ContractStatus.Draft;

    // Informacje dodatkowe
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Użytkownik tworzący umowę
    public int CreatedById { get; set; }

    public User CreatedBy { get; set; } = null!;

    // Kontrola współbieżności
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}