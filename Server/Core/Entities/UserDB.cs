using System.ComponentModel.DataAnnotations;
using Core.Models.DataBase;

namespace Core.Entities;

public class UserDB
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Salt { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    
    public UserRole Role { get; set; } = UserRole.User;

    public string AvatarColor { get; set; } = "#6C63FF";
    public string AvatarLetter { get; set; } = "U";
    
    public string Locale { get; set; }
    public string IpAddress { get; set; } 
    public string UserAgent { get; set; } 
    
    public string Provider { get; set; } = null!;
    
    [EmailAddress]
    public string Email { get; set; } = null!;

    public string Name { get; set; } = null!;
    
    public bool IsEmailVerify { get; set; }
    
    public DateTime? CreatedAt { get; set; }
    
    public ICollection<SessionDB> Sessions {get; set;} = new List<SessionDB>();
}