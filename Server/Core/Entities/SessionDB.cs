using Core.Entities;

namespace Core.Models.DataBase;

public class SessionDB
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    
    public UserDB User { get; set; } = null!;

    public string TokenHash { get; set; } = null!;

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime LastActivityAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public bool IsRevoked { get; set; }
}