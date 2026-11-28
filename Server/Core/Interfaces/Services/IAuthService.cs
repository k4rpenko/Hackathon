using Core.Modules.Requests.Auth;
using Core.Modules.Results;

namespace Core.interfaces.Services;

public interface IAuthService
{
    Task<RegisterResult> AddUserToDB(RegisterDataModule _module);
    Task<string> LoginAsync(RegisterDataModule _module);
    Task<bool> LogoutAsync(string guid);

    Task<string> LoginWithGoogleAsync(GoogleModule _module);
}