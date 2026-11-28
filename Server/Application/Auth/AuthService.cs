using Core.Entities;
using Core.Hash;
using Core.interfaces.Services;
using Core.Models.DataBase;
using Core.Modules.Requests.Auth;
using Core.Modules.Results;
using DALPostgresSQL;
using Microsoft.EntityFrameworkCore;

namespace Application.Auth;

public class AuthService : IAuthService
{
    private readonly IArgon2Hasher _argon2;
    private readonly ISessionToken _sessionToken;
    private readonly AppDbContext _context;

    public AuthService(AppDbContext context, IArgon2Hasher argon2, ISessionToken sessionToken)
    {
        _argon2 = argon2;
        _context = context;
        _sessionToken = sessionToken;
    }
        
        public async Task<RegisterResult> AddUserToDB(RegisterDataModule _module)
        {
            var IsHave = await _context.Users.FirstOrDefaultAsync(s => s.Email == _module.Email);

            if (IsHave != null) return null;
            
            var KeyG = _argon2.GenerateKey().Replace("-", "").ToLower();
            var passwordHash = _argon2.Hash(_module.Password, KeyG);
            var sessionToken = _sessionToken.Generate();

            var newUser = new UserDB
            {
                Name = _module.FullName,
                PasswordHash = passwordHash,
                Email = _module.Email,
                Locale = _module.Locale,
                IpAddress = _module.IpAddress,
                UserAgent = _module.UserAgent,
                Salt = KeyG,
                Role = UserRole.User,
                CreatedAt =  DateTime.UtcNow,
                Provider = "Password",
            };
            

            var newSession = new SessionDB()
            {
                UserId = newUser.Id,
                TokenHash = _sessionToken.Hash(sessionToken),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                LastActivityAt = DateTime.UtcNow,
                IpAddress = _module.IpAddress,
                UserAgent = _module.UserAgent,
                IsRevoked = false
            };
            

            _context.Users.Add(newUser);
            _context.Session.Add(newSession);

            await _context.SaveChangesAsync();


            return new RegisterResult()
            {
                User = newUser,
                SessionToken = sessionToken
            };
        }

    public async Task<string> LoginAsync(RegisterDataModule _module)
    {
        var user = await _context.Users.FirstOrDefaultAsync(x => x.Email ==  _module.Email);

        if (user == null) return null;

        var checkPass = _argon2.Verify(_module.Password, user.Salt, user.PasswordHash);
        
        if(!checkPass) return null;
        
        var sessionToken = _sessionToken.Generate();
        
        var newSession = new SessionDB()
        {
            UserId = user.Id,
            TokenHash = _sessionToken.Hash(sessionToken),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            LastActivityAt = DateTime.UtcNow,
            IpAddress = _module.IpAddress,
            UserAgent = _module.UserAgent,
            IsRevoked = false
        };

        _context.Session.Add(newSession);
        
        await _context.SaveChangesAsync();
        
        return sessionToken;
    }

    public async Task<bool> LogoutAsync(string sessionId)
    {
        var session = await _context.Session.FirstOrDefaultAsync(s => s.TokenHash == _sessionToken.Hash(sessionId));
        if (session == null) return false;
        _context.Session.Remove(session);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<string> LoginWithGoogleAsync(GoogleModule _module)
    {

        var sessionToken = _sessionToken.Generate();
        var IsHave = await _context.Users.FirstOrDefaultAsync(s => s.Email == _module.Email);
        
        if(IsHave != null)
        {
                    
            _context.Session.Add(AddSession(IsHave.Id, _module.Ip ,_module.Agent, sessionToken));
        
            await _context.SaveChangesAsync();
            
            return sessionToken;
        }
        
        var KeyG = _argon2.GenerateKey().Replace("-", "").ToLower();
        var passwordHash = _argon2.Hash(KeyG, KeyG);
        
        
        var newUser = new UserDB
        {
            Name = "User Intrak",
            PasswordHash = passwordHash,
            Email = _module.Email,
            Locale = _module.Locale,
            IpAddress = _module.Ip,
            UserAgent = _module.Agent,
            Salt = KeyG,
            Role = UserRole.User,
            CreatedAt =  DateTime.UtcNow,
            IsEmailVerify = true,
            Provider = "Google"
        };

        _context.Users.Add(newUser);
        _context.Session.Add(AddSession(newUser.Id, _module.Ip ,_module.Agent, sessionToken));
        
        await _context.SaveChangesAsync();
        
        return sessionToken;
    }

    private SessionDB AddSession(Guid Id, string Ip,  string UserAgent, string sessionToken)
    {
        var newSession = new SessionDB()
        {
            UserId = Id,
            TokenHash = _sessionToken.Hash(sessionToken),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            LastActivityAt = DateTime.UtcNow,
            IpAddress = Ip,
            UserAgent = UserAgent,
            IsRevoked = false
        };

        return newSession;
    }
}