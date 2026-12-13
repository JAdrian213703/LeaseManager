using System.ComponentModel.DataAnnotations;

namespace LeaseManager.Api.Contracts.Auth;

public class LoginRequest
{
    [Required(ErrorMessage = "Login jest wymagany.")]
    [MaxLength(
        50,
        ErrorMessage = "Login może mieć maksymalnie 50 znaków."
    )]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hasło jest wymagane.")]
    [MaxLength(
        256,
        ErrorMessage = "Hasło może mieć maksymalnie 256 znaków."
    )]
    public string Password { get; set; } = string.Empty;
}