using System.ComponentModel.DataAnnotations;
using LeaseManager.Api.Models;

namespace LeaseManager.Api.Contracts.LeaseContracts;

public class CreateLeaseContractRequest : IValidatableObject
{
    [Required(ErrorMessage = "Numer umowy jest wymagany.")]
    [StringLength(
        50,
        MinimumLength = 3,
        ErrorMessage = "Numer umowy musi mieć od 3 do 50 znaków."
    )]
    public string Name { get; set; } = string.Empty;

    [Range(
        1,
        int.MaxValue,
        ErrorMessage = "Wybierz prawidłowego klienta."
    )]
    public int ClientId { get; set; }

    [Required(ErrorMessage = "Przedmiot leasingu jest wymagany.")]
    [StringLength(
        200,
        MinimumLength = 2,
        ErrorMessage = "Nazwa przedmiotu musi mieć od 2 do 200 znaków."
    )]
    public string AssetName { get; set; } = string.Empty;

    [Range(
        typeof(decimal),
        "0.01",
        "9999999999999999.99",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Wartość netto musi być większa od zera."
    )]
    public decimal NetValue { get; set; }

    [Range(
        0,
        100,
        ErrorMessage = "Opłata wstępna musi wynosić od 0 do 100%."
    )]
    public decimal InitialPaymentPercent { get; set; }

    [Range(
        0,
        100,
        ErrorMessage = "Wartość wykupu musi wynosić od 0 do 100%."
    )]
    public decimal ResidualValuePercent { get; set; }

    [Required(ErrorMessage = "Data rozpoczęcia jest wymagana.")]
    public DateOnly? StartDate { get; set; }

    [Required(ErrorMessage = "Data zakończenia jest wymagana.")]
    public DateOnly? EndDate { get; set; }

    [Required(ErrorMessage = "Status umowy jest wymagany.")]
    public string Status { get; set; } = string.Empty;

    [MaxLength(
        1000,
        ErrorMessage = "Opis może mieć maksymalnie 1000 znaków."
    )]
    public string? Description { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (StartDate.HasValue &&
            EndDate.HasValue &&
            EndDate.Value <= StartDate.Value)
        {
            yield return new ValidationResult(
                "Data zakończenia musi być późniejsza niż data rozpoczęcia.",
                new[] { nameof(EndDate) }
            );
        }

        if (InitialPaymentPercent + ResidualValuePercent > 100m)
        {
            yield return new ValidationResult(
                "Suma opłaty wstępnej i wykupu nie może przekraczać 100%.",
                new[]
                {
                    nameof(InitialPaymentPercent),
                    nameof(ResidualValuePercent)
                }
            );
        }

        if (!Enum.GetNames<ContractStatus>()
            .Contains(Status, StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                "Niepoprawny status umowy. Dostępne statusy: " +
                "Draft, Signed, Active, Completed.",
                new[] { nameof(Status) }
            );
        }

        if (decimal.Round(NetValue, 2) != NetValue)
        {
            yield return new ValidationResult(
                "Wartość netto może mieć maksymalnie dwa miejsca po przecinku.",
                new[] { nameof(NetValue) }
            );
        }

        if (decimal.Round(InitialPaymentPercent, 2)
            != InitialPaymentPercent)
        {
            yield return new ValidationResult(
                "Opłata wstępna może mieć maksymalnie dwa miejsca po przecinku.",
                new[] { nameof(InitialPaymentPercent) }
            );
        }

        if (decimal.Round(ResidualValuePercent, 2)
            != ResidualValuePercent)
        {
            yield return new ValidationResult(
                "Wykup może mieć maksymalnie dwa miejsca po przecinku.",
                new[] { nameof(ResidualValuePercent) }
            );
        }
    }
}