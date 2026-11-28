namespace Core.Modules.Requests.Auth;

public class UserAuthRequest
{
    public string Email { get; set; }   
    public string? FullName { get; set; }   
    public string Password { get; set; }
}