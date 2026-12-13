using System.ComponentModel.DataAnnotations;
using LeaseManager.Api.Contracts.Common;
using LeaseManager.Api.Models;

namespace LeaseManager.Api.Contracts.LeaseContracts;

public class LeaseContractQuery :
    PaginationQuery,
    IValidatableObject
{
    [MaxLength(30)]
    public string? Status { get; set; }

    [Range(
        1,
        int.MaxValue,
        ErrorMessage = "Niepoprawny identyfikator klienta."
    )]
    public int? ClientId { get; set; }

    [Range(
        typeof(decimal),
        "0",
        "9999999999999999.99",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Minimalna wartość nie może być ujemna."
    )]
    public decimal? MinValue { get; set; }

    [Range(
        typeof(decimal),
        "0",
        "9999999999999999.99",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Maksymalna wartość nie może być ujemna."
    )]
    public decimal? MaxValue { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (MinValue.HasValue &&
            MaxValue.HasValue &&
            MinValue.Value > MaxValue.Value)
        {
            yield return new ValidationResult(
                "Minimalna wartość nie może przekraczać maksymalnej.",
                new[]
                {
                    nameof(MinValue),
                    nameof(MaxValue)
                }
            );
        }

        if (!string.IsNullOrWhiteSpace(Status) &&
            !Enum.GetNames<ContractStatus>()
                .Contains(
                    Status,
                    StringComparer.OrdinalIgnoreCase
                ))
        {
            yield return new ValidationResult(
                "Niepoprawny status umowy.",
                new[] { nameof(Status) }
            );
        }
    }
}