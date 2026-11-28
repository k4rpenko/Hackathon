namespace Core.Modules.Requests.Auth;

public class RegisterDataModule
{
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string FullName { get; set; } = null!;
    
    public string? Locale { get; set; }

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}