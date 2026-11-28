using Core.Entities;

namespace Core.Modules.Results;

public class RegisterResult
{
    public UserDB User { get; set; } = null!;
    public string SessionToken { get; set; } = null!;
}