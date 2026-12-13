namespace LeaseManager.Api.Contracts.LeaseContracts;

public class LeaseContractResponse
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int ClientId { get; set; }

    public string ClientName { get; set; } = string.Empty;

    public string ClientNIP { get; set; } = string.Empty;

    public string AssetName { get; set; } = string.Empty;

    public decimal NetValue { get; set; }

    public decimal InitialPaymentPercent { get; set; }

    public decimal ResidualValuePercent { get; set; }

    public decimal InitialPaymentAmount =>
        decimal.Round(
            NetValue * InitialPaymentPercent / 100m,
            2,
            MidpointRounding.AwayFromZero
        );

    public decimal FinancingAmount =>
        NetValue - InitialPaymentAmount;

    public decimal ResidualValueAmount =>
        decimal.Round(
            NetValue * ResidualValuePercent / 100m,
            2,
            MidpointRounding.AwayFromZero
        );

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedById { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}