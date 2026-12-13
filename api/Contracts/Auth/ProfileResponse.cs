namespace LeaseManager.Api.Contracts.Auth;

public class ProfileResponse
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}