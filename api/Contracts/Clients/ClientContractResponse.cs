namespace LeaseManager.Api.Contracts.Clients;

public class ClientContractResponse
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string AssetName { get; set; } = string.Empty;

    public decimal NetValue { get; set; }

    public decimal InitialPaymentPercent { get; set; }

    public decimal ResidualValuePercent { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string Status { get; set; } = string.Empty;
}