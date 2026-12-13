namespace LeaseManager.Api.Models;

public class User
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.User;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Relacja 1:N - umowy utworzone przez użytkownika
    public ICollection<LeaseContract> CreatedContracts { get; set; }
        = new List<LeaseContract>();
}