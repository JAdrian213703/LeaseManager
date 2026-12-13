using System.ComponentModel.DataAnnotations;

namespace LeaseManager.Api.Contracts.Clients;

public class CreateClientRequest
{
    [Required(ErrorMessage = "Nazwa klienta jest wymagana.")]
    [StringLength(
        200,
        MinimumLength = 2,
        ErrorMessage = "Nazwa klienta musi mieć od 2 do 200 znaków."
    )]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "NIP jest wymagany.")]
    [RegularExpression(
        @"^[0-9]{10}$",
        ErrorMessage = "NIP musi składać się z dokładnie 10 cyfr."
    )]
    public string NIP { get; set; } = string.Empty;

    [Required(ErrorMessage = "Miasto jest wymagane.")]
    [StringLength(
        100,
        MinimumLength = 2,
        ErrorMessage = "Nazwa miasta musi mieć od 2 do 100 znaków."
    )]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres e-mail jest wymagany.")]
    [EmailAddress(ErrorMessage = "Niepoprawny adres e-mail.")]
    [MaxLength(
        254,
        ErrorMessage = "Adres e-mail może mieć maksymalnie 254 znaki."
    )]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Numer telefonu jest wymagany.")]
    [RegularExpression(
        @"^\+?[0-9]{9,15}$",
        ErrorMessage = "Numer telefonu musi zawierać od 9 do 15 cyfr."
    )]
    public string Phone { get; set; } = string.Empty;
}